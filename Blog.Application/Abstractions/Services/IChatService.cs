using Blog.Application.DTOs;

namespace Blog.Application.Abstractions.Services;

/// <summary>
/// Sohbet botunun kullanim senaryolari.
/// </summary>
/// <remarks>
/// Bot yalnizca OKUR. Yorum yazma, giris yapma, yazi olusturma gibi yan
/// etkili hicbir islem bu arayuzden yapilamaz; boylece istem enjeksiyonunun
/// en kotu sonucu yanlis bir cevap olur, veri kaybi olamaz.
/// </remarks>
public interface IChatService
{
    /// <summary>Arayuzde cip olarak gosterilecek hazir sorular.</summary>
    IReadOnlyList<ChatPresetDTO> GetPresets();

    Task<ChatResponseDTO> AskAsync(ChatRequestDTO request, CancellationToken cancellationToken = default);
}
