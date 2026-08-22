using Blog.Domain.Entities;

namespace Blog.Application.Abstractions.Persistence;

public interface ICategoryRepository : IRepository<Category>
{
    Task<Category?> GetByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> GetAllOrderedByNameAsync(CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(string name, int? excludingCategoryId = null, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(string slug, int? excludingCategoryId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verilen kategorilerin yazi sayilarini TEK sorguda dondurur.
    /// Onceki surumde her kategori icin Include(c =&gt; c.Posts) ile tum yazi
    /// satirlari bellege cekilip .Count aliniyordu; bu onun yerini alir.
    /// </summary>
    Task<IReadOnlyDictionary<int, int>> GetPostCountsAsync(
        IReadOnlyCollection<int> categoryIds,
        CancellationToken cancellationToken = default);
}
