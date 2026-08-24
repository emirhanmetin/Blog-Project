namespace Blog.Application.Abstractions.AI;

/// <summary>Gecmisteki tek bir konusma turu.</summary>
public sealed record AiTurn(string Role, string Content);

/// <summary>
/// Modele gonderilecek hazir istek. Promptun ICERIGINE Application karar
/// verir; bu tip yalnizca tasir.
/// </summary>
public sealed record AiCompletionRequest(
    string SystemPrompt,
    string UserPrompt,
    string? ResponseJsonSchema = null);

/// <summary>
/// Tek bir model cagrisinin tukettigi kaynak.
/// </summary>
/// <remarks>
/// Abonelikle calisirken <see cref="CostUsd"/> bir fatura DEGILDIR; kota
/// tuketiminin olculebilir karsiligidir. Ayri ayri tasinmalarinin sebebi
/// dordunun de farkli maliyette olmasi: onbellekten okunan giris en ucuz,
/// uretilen cikti en pahalidir.
/// </remarks>
public sealed record AiUsage(
    int InputTokens,
    int OutputTokens,
    int CacheReadTokens,
    int CacheCreationTokens,
    decimal CostUsd)
{
    /// <summary>Modelin gercekten isledigi toplam token (giris + onbellek + cikti).</summary>
    public int TotalTokens => InputTokens + CacheReadTokens + CacheCreationTokens + OutputTokens;
}

/// <summary>
/// Model cevabi. Basarisizlik bir istisna degil bir sonuctur: sohbet botunda
/// modele ulasamamak beklenen bir durumdur ve ust katman bunu sessizce
/// arama sonucuna dusurerek karsilar.
/// </summary>
public sealed record AiCompletionResult(
    bool Succeeded,
    string Text,
    string? FailureReason,
    AiUsage? Usage = null)
{
    public static AiCompletionResult Ok(string text, AiUsage? usage = null) => new(true, text, null, usage);

    public static AiCompletionResult Fail(string reason) => new(false, string.Empty, reason);
}

/// <summary>
/// Dil modeli saglayicisinin soyutlamasi.
/// </summary>
/// <remarks>
/// Application katmani hangi modelin, hangi surecin veya hangi HTTP ucunun
/// kullanildigini bilmez. Bugunku implementasyon "claude" komut satiri
/// aracini bir alt surec olarak calistirir; yarin bir HTTP istemcisine
/// gecilirse degisen tek yer Infrastructure olur.
/// </remarks>
public interface IChatCompletionClient
{
    /// <summary>
    /// Saglayici su an kullanilabilir mi. False ise <see cref="CompleteAsync"/>
    /// hic cagrilmaz ve soru dogrudan yedek katmana duser.
    /// </summary>
    bool IsAvailable { get; }

    Task<AiCompletionResult> CompleteAsync(
        AiCompletionRequest request,
        CancellationToken cancellationToken = default);
}
