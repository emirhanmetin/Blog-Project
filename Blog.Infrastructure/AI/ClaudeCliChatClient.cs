using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Blog.Application.Abstractions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Blog.Infrastructure.AI;

/// <summary>
/// Dil modeline "claude" komut satiri aracini bir alt surec olarak
/// calistirarak erisir.
/// </summary>
/// <remarks>
/// <para>
/// <b>Neden HTTP degil de alt surec:</b> proje bir API anahtariyla degil,
/// makinedeki Claude aboneligiyle calisir. Ek fatura cikmaz; kullanim
/// aboneligin kotasindan duser.
/// </para>
/// <para>
/// <b>Ucretli yola dusmemesi icin:</b> alt surecin ortamindan
/// ANTHROPIC_API_KEY ve ANTHROPIC_AUTH_TOKEN silinir (var olduklarinda CLI
/// onlari abonelik oturumuna TERCIH eder) ve ilk cagridan once
/// "claude auth status" ile oturumun gercekten abonelik oldugu dogrulanir.
/// Dogrulanamazsa model hic cagrilmaz.
/// </para>
/// <para>
/// <b>Guvenlik:</b> "claude" sunucuda calisan, kabuk yetenegi olan bir
/// ajandir. Onlemler katmanli: butun araclar kapatilir (--tools ""),
/// makineye ozel yapilandirma devre disi birakilir (--safe-mode) ve surec
/// bos bir calisma dizininde baslatilir. Kullanici metni hicbir zaman komut
/// satirina yazilmaz, yalnizca stdin ile gecer; boylece arguman enjeksiyonu
/// mumkun degildir.
/// </para>
/// </remarks>
public sealed class ClaudeCliChatClient : IChatCompletionClient, IDisposable
{
    /// <summary>Abonelik oturumunun "claude auth status" ciktisindaki karsiligi.</summary>
    private const string SubscriptionAuthMethod = "claude.ai";

    private static readonly TimeSpan AuthProbeTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Ucretli yola sokabilecek degiskenler. CLI bunlari abonelik
    /// oturumundan once degerlendirdigi icin alt surecte bulunmamalidirlar.
    /// </summary>
    private static readonly string[] BillingEnvironmentVariables =
    [
        "ANTHROPIC_API_KEY",
        "ANTHROPIC_AUTH_TOKEN",
        "ANTHROPIC_BASE_URL"
    ];

    /// <summary>
    /// Uygulama bir Claude Code oturumundan baslatilmissa miras kalan
    /// degiskenler. Alt surece sizarsa onu ic ice calisan bir ajan
    /// sanmasina yol acabilir.
    /// </summary>
    private static readonly string[] InheritedSessionVariables =
    [
        "CLAUDECODE",
        "CLAUDE_CODE_ENTRYPOINT",
        "CLAUDE_CODE_SSE_PORT"
    ];

    private readonly ClaudeCliOptions _options;
    private readonly ILogger<ClaudeCliChatClient> _logger;
    private readonly SemaphoreSlim _concurrency;
    private readonly Lazy<Task<bool>> _subscriptionVerified;
    private readonly string _executable;
    private readonly string _workingDirectory;

    public ClaudeCliChatClient(IOptions<ClaudeCliOptions> options, ILogger<ClaudeCliChatClient> logger)
    {
        _options = options.Value;
        _logger = logger;
        _concurrency = new SemaphoreSlim(Math.Max(1, _options.MaxConcurrency));
        _executable = ResolveExecutable(_options.ExecutablePath);
        _workingDirectory = CreateIsolatedWorkingDirectory();

        // Dogrulama ilk soruya kadar ertelenir ki uygulama acilisi bir alt
        // surec beklemesin. Sonuc surec omru boyunca onbelleklenir; oturum
        // sonradan acilirsa uygulamanin yeniden baslatilmasi gerekir.
        _subscriptionVerified = new Lazy<Task<bool>>(
            VerifySubscriptionAsync,
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public bool IsAvailable => _options.Enabled;

    public async Task<AiCompletionResult> CompleteAsync(
        AiCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_options.Enabled)
            return AiCompletionResult.Fail("Claude CLI yapılandırmayla kapatılmış.");

        if (!await _subscriptionVerified.Value)
            return AiCompletionResult.Fail("Abonelik oturumu doğrulanamadı; model çağrılmadı.");

        // Her surec bir Node calisma zamani demek. Es zamanlilik sinirli
        // tutulur; bekleyen istek zaman asimina ugrarsa yedek katman devralir.
        await _concurrency.WaitAsync(cancellationToken);

        try
        {
            return await RunAsync(request, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Claude CLI çağrısı beklenmedik biçimde başarısız oldu.");
            return AiCompletionResult.Fail(exception.Message);
        }
        finally
        {
            _concurrency.Release();
        }
    }

    private async Task<AiCompletionResult> RunAsync(
        AiCompletionRequest request,
        CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        var startInfo = CreateStartInfo();
        foreach (var argument in BuildArguments(request))
            startInfo.ArgumentList.Add(argument);

        var stopwatch = Stopwatch.StartNew();

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        // Kullanici metni komut satirina degil stdin'e yazilir.
        await process.StandardInput.WriteAsync(request.UserPrompt.AsMemory(), deadline.Token);
        process.StandardInput.Close();

        // Cikti akislari surec beklenmeden once okunmaya baslar; aksi halde
        // dolan bir boru sureci kilitler.
        var standardOutput = process.StandardOutput.ReadToEndAsync(deadline.Token);
        var standardError = process.StandardError.ReadToEndAsync(deadline.Token);

        try
        {
            await process.WaitForExitAsync(deadline.Token);
        }
        catch (OperationCanceledException)
        {
            Terminate(process);

            // Istegi kullanici iptal ettiyse bu bir model hatasi degildir;
            // yalnizca sure asimi yedek katmana dusurulur.
            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogWarning(
                "Claude CLI {Timeout} saniyede yanıt vermedi, süreç sonlandırıldı.",
                _options.TimeoutSeconds);

            return AiCompletionResult.Fail("Model zaman aşımına uğradı.");
        }

        var output = await standardOutput;
        var error = await standardError;

        if (process.ExitCode != 0)
        {
            _logger.LogWarning(
                "Claude CLI {ExitCode} kodu ile çıktı. stderr: {Error}",
                process.ExitCode,
                Shorten(error));

            return AiCompletionResult.Fail($"Model çağrısı başarısız (çıkış kodu {process.ExitCode}).");
        }

        return ReadEnvelope(output, stopwatch.Elapsed);
    }

    /// <summary>
    /// CLI'nin JSON zarfini okur.
    /// </summary>
    /// <remarks>
    /// Dikkat: "result" alani JSON'un kendisi degil, JSON ICEREN bir
    /// metindir. Yapisal cikti istendiginde bile boyledir; bu yuzden zarf
    /// burada, ic cevap ise Application katmaninda ayristirilir.
    /// </remarks>
    private AiCompletionResult ReadEnvelope(string output, TimeSpan elapsed)
    {
        var trimmed = output.Trim();

        if (trimmed.Length == 0)
            return AiCompletionResult.Fail("Model boş çıktı döndürdü.");

        try
        {
            using var document = JsonDocument.Parse(trimmed);
            var root = document.RootElement;

            if (root.TryGetProperty("is_error", out var isError) && isError.ValueKind is JsonValueKind.True)
            {
                _logger.LogWarning("Claude CLI hata bildirdi: {Subtype}", TextOf(root, "subtype"));
                return AiCompletionResult.Fail("Model şu an yanıt veremiyor.");
            }

            if (!root.TryGetProperty("result", out var result) || result.ValueKind is not JsonValueKind.String)
                return AiCompletionResult.Fail("Model cevabı beklenen biçimde değil.");

            var text = result.GetString() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(text))
                return AiCompletionResult.Fail("Model boş cevap döndürdü.");

            var usage = ReadUsage(root);

            // Abonelikle calisirken bu tutar bir fatura degil, kota
            // tuketiminin olculebilir karsiligidir. Kayda gecmesi "bu bot ne
            // kadar yiyor" sorusunu cevaplanabilir kilar.
            _logger.LogInformation(
                "Claude CLI cevapladı: {Elapsed} ms, {Tokens} token, kota karşılığı {Cost} USD.",
                (int)elapsed.TotalMilliseconds,
                usage?.TotalTokens ?? 0,
                TextOf(root, "total_cost_usd"));

            return AiCompletionResult.Ok(text, usage);
        }
        catch (JsonException)
        {
            _logger.LogWarning("Claude CLI çıktısı JSON olarak okunamadı: {Output}", Shorten(trimmed));
            return AiCompletionResult.Fail("Model cevabı okunamadı.");
        }
    }

    private IEnumerable<string> BuildArguments(AiCompletionRequest request)
    {
        yield return "-p";

        yield return "--output-format";
        yield return "json";

        // Varsayilan sistem promptunun YERINE gecer. Verilmezse Claude
        // Code'un kendi kodlama ajani promptu her istege eklenir: hem
        // kotadan gereksiz yer hem de botun uslubunu bozar.
        yield return "--system-prompt";
        yield return request.SystemPrompt;

        // Butun araclar kapali: bot dosya okumaz, yazmaz, komut calistirmaz.
        yield return "--tools";
        yield return string.Empty;

        yield return "--model";
        yield return _options.Model;

        if (!string.IsNullOrWhiteSpace(_options.FallbackModel))
        {
            yield return "--fallback-model";
            yield return _options.FallbackModel;
        }

        if (!string.IsNullOrWhiteSpace(request.ResponseJsonSchema))
        {
            yield return "--json-schema";
            yield return request.ResponseJsonSchema;
        }

        // Makineye ozel her sey disarida: CLAUDE.md, hook'lar, eklentiler,
        // MCP sunuculari. Sunucudaki bot gelistiricinin yerel
        // yapilandirmasindan etkilenmemeli.
        yield return "--safe-mode";
        yield return "--disable-slash-commands";

        // Her web istegi icin diske oturum dosyasi yazilmasin.
        yield return "--no-session-persistence";

        yield return "--max-budget-usd";
        yield return _options.MaxBudgetUsd.ToString(CultureInfo.InvariantCulture);
    }

    private ProcessStartInfo CreateStartInfo()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _executable,
            WorkingDirectory = _workingDirectory,

            // Kabuk devre disi: komut satiri isletim sistemine dizi olarak
            // verilir, hicbir yerde metin olarak birlestirilmez.
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,

            // Windows'ta varsayilan kod sayfasi Turkce karakterleri bozar.
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false)
        };

        foreach (var variable in BillingEnvironmentVariables)
            startInfo.Environment.Remove(variable);

        foreach (var variable in InheritedSessionVariables)
            startInfo.Environment.Remove(variable);

        if (!string.IsNullOrWhiteSpace(_options.OAuthToken))
            startInfo.Environment["CLAUDE_CODE_OAUTH_TOKEN"] = _options.OAuthToken;

        return startInfo;
    }

    /// <summary>
    /// Oturumun abonelik oturumu oldugunu dogrular. Bu kontrol gecmeden
    /// hicbir model cagrisi yapilmaz; kullanicinin acik talebi botun ek
    /// ucret dogurmamasidir.
    /// </summary>
    private async Task<bool> VerifySubscriptionAsync()
    {
        try
        {
            using var deadline = new CancellationTokenSource(AuthProbeTimeout);

            var startInfo = CreateStartInfo();
            startInfo.ArgumentList.Add("auth");
            startInfo.ArgumentList.Add("status");

            using var process = new Process { StartInfo = startInfo };
            process.Start();
            process.StandardInput.Close();

            var outputTask = process.StandardOutput.ReadToEndAsync(deadline.Token);
            await process.WaitForExitAsync(deadline.Token);

            var authMethod = ExtractAuthMethod(await outputTask);

            if (string.Equals(authMethod, SubscriptionAuthMethod, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation(
                    "Claude CLI abonelik oturumuyla doğrulandı; model çağrıları ek ücret doğurmaz.");

                return true;
            }

            _logger.LogWarning(
                "Claude CLI abonelik oturumu bulunamadı (authMethod: {AuthMethod}). Ek ücret "
                + "doğmaması için model devre dışı bırakıldı; sohbet botu hazır sorular ve arama "
                + "ile çalışmaya devam edecek. 'claude setup-token' ile üretilen değeri "
                + "Claude:OAuthToken olarak tanımlayabilirsin.",
                authMethod ?? "yok");

            return false;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Claude CLI çalıştırılamadı ({Executable}). Sohbet botu modelsiz çalışacak.",
                _executable);

            return false;
        }
    }

    /// <summary>
    /// "claude auth status" JSON dondurur ama ciktinin basinda guncelleme
    /// uyarisi gibi satirlar olabilir; JSON govdesi metnin icinden ayiklanir.
    /// </summary>
    private static string? ExtractAuthMethod(string output)
    {
        var start = output.IndexOf('{');
        var end = output.LastIndexOf('}');

        if (start < 0 || end <= start)
            return null;

        try
        {
            using var document = JsonDocument.Parse(output[start..(end + 1)]);

            return document.RootElement.TryGetProperty("authMethod", out var authMethod)
                   && authMethod.ValueKind is JsonValueKind.String
                ? authMethod.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Calistirilacak dosyayi bulur. Windows'ta yerel ikili ("claude.exe")
    /// aranir; bulunamazsa toplu is sarmalayicisi ("claude.cmd") kullanilir.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Bu ayrim onemsiz gorunup gercekten bozuyor. npm'in urettigi
    /// "claude.cmd" bir toplu is dosyasidir ve isletim sistemi onu
    /// "cmd.exe /c" ile calistirir; cmd de argumanlari <c>%*</c> ile YENIDEN
    /// ayristirir. Cok satirli ve icinde tirnak gecen bir arguman
    /// (bizim sistem promptumuz tam olarak boyle) bu asamada parcalanir:
    /// prompt bozulur ve ardindan gelen secenekler yutulur. Sonucu sessizdir
    /// -- surec 0 ile doner, model cevap verir, ama ne kurallarimizi ne de
    /// cevap semasini gormustur.
    /// </para>
    /// <para>
    /// Yerel ikili dogrudan calistirildiginda araya kabuk girmez ve
    /// argumanlar cocuk surece oldugu gibi ulasir.
    /// </para>
    /// </remarks>
    private static string ResolveExecutable(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return "claude";

        foreach (var directory in PathDirectories())
        {
            // Yerel kurulum ("claude install") ikiliyi dogrudan PATH'e koyar.
            var native = Path.Combine(directory, "claude.exe");
            if (File.Exists(native))
                return native;

            // npm kurulumunda PATH'teki "claude.cmd" yalnizca bir
            // sarmalayicidir; asil ikili paketin bin klasorundedir.
            var packaged = Path.Combine(
                directory, "node_modules", "@anthropic-ai", "claude-code", "bin", "claude.exe");

            if (File.Exists(packaged))
                return packaged;
        }

        // Yerel ikili bulunamadi. Sarmalayici calisir ama uzun promptu
        // bozabilir; en azindan bot tamamen susmaz.
        return "claude.cmd";
    }

    private static IEnumerable<string> PathDirectories()
    {
        var path = Environment.GetEnvironmentVariable("PATH");

        if (string.IsNullOrWhiteSpace(path))
            yield break;

        foreach (var entry in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = entry.Trim('"').Trim();

            if (trimmed.Length > 0 && !trimmed.Any(Path.GetInvalidPathChars().Contains))
                yield return trimmed;
        }
    }

    /// <summary>
    /// Bos ve ayri bir calisma dizini: CLI'nin bulabilecegi hicbir proje
    /// dosyasi olmasin. --safe-mode ile birlikte ikinci savunma katmani.
    /// </summary>
    private static string CreateIsolatedWorkingDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "blogproje-chat");
        Directory.CreateDirectory(path);

        return path;
    }

    private void Terminate(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Zaman aşımına uğrayan Claude CLI süreci sonlandırılamadı.");
        }
    }

    /// <summary>
    /// CLI ciktisindaki "usage" bolumunu okur. Bolum yoksa null doner ve
    /// sayac gosterilmez — eksik veri, uydurulmus sifirdan iyidir.
    /// </summary>
    private static AiUsage? ReadUsage(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out var usage) || usage.ValueKind is not JsonValueKind.Object)
            return null;

        return new AiUsage(
            IntOf(usage, "input_tokens"),
            IntOf(usage, "output_tokens"),
            IntOf(usage, "cache_read_input_tokens"),
            IntOf(usage, "cache_creation_input_tokens"),
            DecimalOf(root, "total_cost_usd"));
    }

    private static int IntOf(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value)
        && value.ValueKind is JsonValueKind.Number
        && value.TryGetInt32(out var number)
            ? number
            : 0;

    private static decimal DecimalOf(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value)
        && value.ValueKind is JsonValueKind.Number
        && value.TryGetDecimal(out var number)
            ? number
            : 0m;

    private static string? TextOf(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) ? value.ToString() : null;

    private static string Shorten(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "(boş)"
        : value.Length <= 400 ? value
        : value[..400] + "...";

    public void Dispose() => _concurrency.Dispose();
}
