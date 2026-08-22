using Blog.Application.DTOs;
using Blog.Domain.Entities;

namespace Blog.Application.Abstractions.Persistence;

public interface IPostRepository : IRepository<Post>
{
    Task<Post?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sayfalanmis, istege bagli olarak kategoriye ve arama metnine gore
    /// filtrelenmis liste. Toplam kayit sayisi ayni cagriyla doner.
    /// </summary>
    Task<(IReadOnlyList<Post> Items, int TotalCount)> GetPagedAsync(
        PageRequest page,
        int? categoryId = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Post>> GetLatestPostsAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>Goruntulenmeye gore en cok okunanlar.</summary>
    Task<IReadOnlyList<Post>> GetPopularPostsAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>Ana sayfada one cikan yazi. Isaretli yazi yoksa en yenisi doner.</summary>
    Task<Post?> GetFeaturedPostAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(string slug, int? excludingPostId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verilen yazilarin yorum sayilarini TEK sorguda dondurur.
    /// Yazi basina ayri sorgu atmak (N+1) yerine bu kullanilir.
    /// </summary>
    Task<IReadOnlyDictionary<int, int>> GetCommentCountsAsync(
        IReadOnlyCollection<int> postIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tum yazilarin goruntulenme toplami. Kayitlari bellege cekip
    /// toplamak yerine veritabaninda SUM ile hesaplanir.
    /// </summary>
    Task<int> GetTotalViewCountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Goruntulenme sayacini veritabani tarafinda artirir. Kaydi cekip
    /// geri yazmak yerine tek UPDATE kullanilir; es zamanli okumalarda
    /// sayac kaybi olmaz.
    /// </summary>
    Task IncrementViewCountAsync(int postId, CancellationToken cancellationToken = default);
}
