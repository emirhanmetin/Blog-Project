using Blog.Application.Abstractions.AI;
using Blog.Application.Abstractions.Services;
using Blog.Application.Chat;
using Blog.Application.DTOs;

namespace Blog.Application.Services;

/// <summary>
/// Sohbet botunun orkestratoru. Bir soruyu sirayla uc katmana sunar ve ilk
/// cevap verene birakir.
/// </summary>
/// <remarks>
/// <para>Katman 0 — hazir soru cipi: dogrudan veritabanindan, milisaniyeler icinde.</para>
/// <para>Katman 1 — serbest metin bir hazir soruya denk geliyorsa yine ayni yol.</para>
/// <para>Katman 2 — geri kalan sorular: once yaziler aranir, bulunanlar baglam
/// olarak modele verilir.</para>
/// <para>Katman 3 — model kullanilamiyorsa (kota, yapilandirma, zaman asimi)
/// arama sonucuyla yetinilir. Bot hicbir kosulda "hata" ekrani gostermez.</para>
/// </remarks>
public sealed class ChatService : IChatService
{
    /// <summary>Modele baglam olarak verilecek en fazla yazi sayisi.</summary>
    private const int ContextPostCount = 5;

    /// <summary>
    /// Tam metni modele gonderilecek en fazla yazi sayisi.
    /// </summary>
    /// <remarks>
    /// Arama sonuclari liste ucundan gelir ve liste uclari Content alanini
    /// bilincli olarak bos birakir (bkz. PostDTO). Bu yuzden model, okunmakta
    /// olan yazi disinda hicbir yazinin tam metnini goremiyordu: ayrintili bir
    /// soruya "elimde ayrinti yok" demek zorunda kaliyordu. Burada en alakali
    /// birkac yazinin tam metni tek tek cekilip baglama eklenir.
    ///
    /// Sayi bilincli olarak kucuk: her yazi bir ek sorgu ve bin(ler)ce
    /// karakter demek. Butun baglami tam metinle doldurmak hem sorgu sayisini
    /// hem istem boyutunu bes katina cikarirdi.
    /// </remarks>
    private const int FullContentPostCount = 2;

    private readonly IPostService _postService;
    private readonly PresetAnswerService _presetAnswers;
    private readonly IChatCompletionClient _completionClient;
    private readonly SiteInfo _siteInfo;

    public ChatService(
        IPostService postService,
        PresetAnswerService presetAnswers,
        IChatCompletionClient completionClient,
        SiteInfo siteInfo)
    {
        _postService = postService;
        _presetAnswers = presetAnswers;
        _completionClient = completionClient;
        _siteInfo = siteInfo;
    }

    public IReadOnlyList<ChatPresetDTO> GetPresets() =>
        ChatPresets.All.Select(PresetAnswerService.ToDto).ToList();

    public async Task<ChatResponseDTO> AskAsync(
        ChatRequestDTO request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var message = request.Message?.Trim() ?? string.Empty;
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        // Katman 0 ve 1. Cip kimligi geldiyse metne hic bakilmaz.
        var preset = ChatPresets.ById(request.PresetId) ?? ChatPresets.Match(message);
        if (preset is not null)
            return await _presetAnswers.AnswerAsync(preset, cancellationToken);

        // Geri alma her iki alt katmanin da ortak girdisi: model varsa baglam,
        // yoksa dogrudan cevabin kendisi olur.
        var context = await RetrieveAsync(message, request.CurrentSlug, cancellationToken);

        if (!_completionClient.IsAvailable)
            return Fallback(context);

        var completion = await _completionClient.CompleteAsync(
            ChatPromptBuilder.Build(
                _siteInfo,
                message,
                context,
                TrimHistory(request.History),
                request.CurrentSlug),
            cancellationToken);

        if (!completion.Succeeded)
            return Fallback(context);

        var (answer, citedSlugs) = ChatPromptBuilder.ParseAnswer(completion.Text);

        if (string.IsNullOrWhiteSpace(answer))
            return Fallback(context);

        // Model yalnizca kendisine verilen yazilara atif yapabilir. Listede
        // olmayan bir slug uretmisse sessizce dusulur; boylece arayuzde
        // hicbir zaman kirik veya uydurma bir baglanti olusmaz.
        var sources = context
            .Where(post => citedSlugs.Contains(post.Slug, StringComparer.OrdinalIgnoreCase))
            .Select(PresetAnswerService.ToSource)
            .ToList();

        return new ChatResponseDTO
        {
            Answer = answer,
            Sources = sources,
            Origin = ChatAnswerOrigin.Ai,
            Suggestions = _presetAnswers.SuggestionsExcept(null),
            Usage = ToUsageDto(completion.Usage)
        };
    }

    /// <summary>
    /// Model kullanim bilgisini arayuze tasinacak bicime cevirir. Saglayici
    /// kullanim bildirmediyse null kalir; arayuz de sayaci gostermez.
    /// </summary>
    private static ChatUsageDTO? ToUsageDto(AiUsage? usage) =>
        usage is null
            ? null
            : new ChatUsageDTO
            {
                InputTokens = usage.InputTokens,
                OutputTokens = usage.OutputTokens,
                CacheReadTokens = usage.CacheReadTokens,
                CacheCreationTokens = usage.CacheCreationTokens,
                TotalTokens = usage.TotalTokens,
                CostUsd = usage.CostUsd
            };

    /// <summary>
    /// Soruyla ilgili yazilari toplar. Depo aramasi tek terimli oldugu icin
    /// her anahtar kelime ayri sorgulanir ve sonuclar slug uzerinden
    /// tekillestirilir.
    /// </summary>
    private async Task<IReadOnlyList<PostDTO>> RetrieveAsync(
        string message,
        string? currentSlug,
        CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, PostDTO>(StringComparer.OrdinalIgnoreCase);

        // Okunmakta olan yazi baglamin merkezidir: "bu yazi ne anlatiyor"
        // sorusu, arama terimlerinin hicbiri tutmasa da cevaplanabilmeli.
        if (!string.IsNullOrWhiteSpace(currentSlug))
        {
            var current = await _postService.GetForReadingAsync(currentSlug, cancellationToken);
            if (current is not null)
                found[current.Slug] = current;
        }

        foreach (var term in ChatKeywords.Extract(message))
        {
            if (found.Count >= ContextPostCount)
                break;

            var page = new PageRequest { Page = 1, PageSize = ContextPostCount };
            var matches = await _postService.GetPagedAsync(page, null, term, cancellationToken);

            foreach (var post in matches.Items)
            {
                if (found.Count >= ContextPostCount)
                    break;

                found.TryAdd(post.Slug, post);
            }
        }

        // Hicbir terim tutmadiysa en yeni yazilarla bir baglam kurulur; model
        // "ilgili yazi yok" derken bile sitede ne oldugunu soyleyebilsin.
        if (found.Count == 0)
        {
            foreach (var post in await _postService.GetLatestPostsAsync(ContextPostCount, cancellationToken))
                found.TryAdd(post.Slug, post);
        }

        var context = found.Values.ToList();
        await AttachFullContentAsync(context, cancellationToken);

        return context;
    }

    /// <summary>
    /// Baglamin en basindaki birkac yaziya tam metnini ekler.
    /// </summary>
    /// <remarks>
    /// Liste uclarindan gelen DTO'larin Content alani bostur; tam metin
    /// yalnizca tekil yazi ucunda doldurulur. Sira onemlidir: liste, once
    /// okunmakta olan yazi sonra arama isabetleri olacak sekilde kuruldugu
    /// icin bastaki yazilar en alakali olanlardir.
    ///
    /// GetForReadingAsync kullanilir, GetBySlugAsync degil: ikincisi
    /// goruntulenme sayacini artirir ve botun bir yaziyi baglama almasi o
    /// yaziyi "okunmus" saymamalidir.
    /// </remarks>
    private async Task AttachFullContentAsync(
        List<PostDTO> context,
        CancellationToken cancellationToken)
    {
        var remaining = FullContentPostCount;

        for (var index = 0; index < context.Count && remaining > 0; index++)
        {
            // Okunmakta olan yazinin metni zaten dolu; kotadan dusulur ama
            // yeniden cekilmez.
            if (!string.IsNullOrWhiteSpace(context[index].Content))
            {
                remaining--;
                continue;
            }

            var full = await _postService.GetForReadingAsync(context[index].Slug, cancellationToken);
            if (full is null)
                continue;

            context[index] = full;
            remaining--;
        }
    }

    private ChatResponseDTO Fallback(IReadOnlyList<PostDTO> context)
    {
        var sources = context.Select(PresetAnswerService.ToSource).ToList();

        var answer = sources.Count > 0
            ? "Bu soruyu şu an yanıtlayamıyorum, ama şu yazılar ilgili olabilir:"
            : "Bu soruyu şu an yanıtlayamıyorum. Aşağıdaki hazır sorulardan birini deneyebilirsin.";

        return new ChatResponseDTO
        {
            Answer = answer,
            Sources = sources,
            Origin = ChatAnswerOrigin.Fallback,
            Suggestions = _presetAnswers.SuggestionsExcept(null)
        };
    }

    /// <summary>
    /// Gecmis istemciden gelir, dolayisiyla uzunlugu guvenilir degildir;
    /// sunucu son turlar disindakileri atar.
    /// </summary>
    private static IReadOnlyList<AiTurn> TrimHistory(IReadOnlyList<ChatTurnDTO>? history) =>
        history is null || history.Count == 0
            ? []
            : history
                .TakeLast(ChatRequestDTO.MaxHistoryTurns)
                .Select(turn => new AiTurn(turn.Role, turn.Content))
                .ToList();
}
