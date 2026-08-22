using Blog.Application.Abstractions.AI;

namespace Blog.Infrastructure.AI;

/// <summary>
/// Dil modeli saglayicisi yokken devreye giren istemci.
/// </summary>
/// <remarks>
/// <para>
/// Bot bir "eklenti" degil, urunun parcasidir: model olmadan da calismak
/// zorundadir. Bu implementasyon <see cref="IsAvailable"/> ile "beni hic
/// cagirma" der; ust katman soruyu arama sonucuna dusurur ve kullanici
/// hicbir zaman bozuk bir arayuz gormez.
/// </para>
/// <para>
/// Faz 3'te yerini "claude" komut satiri aracini calistiran istemci alacak;
/// o istemci de abonelik dogrulanamazsa yine buraya duser.
/// </para>
/// </remarks>
public sealed class UnavailableChatClient : IChatCompletionClient
{
    public bool IsAvailable => false;

    public Task<AiCompletionResult> CompleteAsync(
        AiCompletionRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(AiCompletionResult.Fail("Dil modeli sağlayıcısı yapılandırılmamış."));
}
