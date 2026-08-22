using Blog.Application.DTOs;

namespace Blog.Application.Abstractions.Services;

/// <summary>
/// Yazi ile ilgili kullanim senaryolari.
/// </summary>
/// <remarks>
/// Bu arayuz bilincli olarak Domain entity'si degil DTO dondurur.
/// Entity'nin sunum katmanina sizmasi iki sorun dogurur: sunum katmani
/// Domain'in ic yapisina baglanir ve entity uzerindeki davranis
/// (SetTitle, MarkAsDeleted ...) is kurallarini atlayarak cagirilabilir hale gelir.
/// </remarks>
public interface IPostService
{
    Task<PostDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Yazi detayi. Goruntulenme sayacini artirir.</summary>
    Task<PostDTO?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yaziyi goruntulenme sayacini ARTIRMADAN getirir.
    /// </summary>
    /// <remarks>
    /// Sohbet botu gibi ic tuketiciler icindir. GetBySlugAsync kullanilsaydi
    /// bot bir yaziyi her okudugunda o yazinin okunma sayisi sisecek, populer
    /// yazi siralamasi bozulacakti.
    /// </remarks>
    Task<PostDTO?> GetForReadingAsync(string slug, CancellationToken cancellationToken = default);

    Task<PagedResult<PostDTO>> GetPagedAsync(
        PageRequest page,
        int? categoryId = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostDTO>> GetLatestPostsAsync(int count, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostDTO>> GetPopularPostsAsync(int count, CancellationToken cancellationToken = default);

    Task<PostDTO?> GetFeaturedPostAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostDTO>> GetPostsByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);

    /// <summary>Olusturulan yazinin kimligini dondurur. Yazar, ICurrentUser'dan alinir.</summary>
    Task<int> CreateAsync(CreatePostDTO request, CancellationToken cancellationToken = default);

    /// <summary>Yalnizca yazinin sahibi veya Admin guncelleyebilir.</summary>
    Task UpdateAsync(int id, UpdatePostDTO request, CancellationToken cancellationToken = default);

    /// <summary>Yalnizca yazinin sahibi veya Admin silebilir.</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
