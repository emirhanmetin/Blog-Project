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
/// Model cevabi. Basarisizlik bir istisna degil bir sonuctur: sohbet botunda
/// modele ulasamamak beklenen bir durumdur ve ust katman bunu sessizce
/// arama sonucuna dusurerek karsilar.
/// </summary>
public sealed record AiCompletionResult(bool Succeeded, string Text, string? FailureReason)
{
    public static AiCompletionResult Ok(string text) => new(true, text, null);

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
