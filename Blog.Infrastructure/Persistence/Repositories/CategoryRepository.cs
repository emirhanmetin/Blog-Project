using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Entities;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence.Repositories;

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(BlogDbContext context) : base(context)
    {
    }

    /// <summary>
    /// ToLower() karsilastirmasi bilincli olarak kullanilmiyor: sorgunun
    /// her iki tarafina fonksiyon uygulamak Name uzerindeki unique indeksi
    /// devre disi birakip tablo taramasina yol acar. SQL Server'in
    /// varsayilan harmanlamasi zaten harf duyarsizdir.
    /// </summary>
    public async Task<Category?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(category => category.Name == name, cancellationToken);
    }

    public async Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(category => category.Slug == slug, cancellationToken);
    }

    public async Task<IReadOnlyList<Category>> GetAllOrderedByNameAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> NameExistsAsync(
        string name,
        int? excludingCategoryId = null,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(
                category => category.Name == name
                    && (excludingCategoryId == null || category.Id != excludingCategoryId),
                cancellationToken);
    }

    public async Task<bool> SlugExistsAsync(
        string slug,
        int? excludingCategoryId = null,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(
                category => category.Slug == slug
                    && (excludingCategoryId == null || category.Id != excludingCategoryId),
                cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetPostCountsAsync(
        IReadOnlyCollection<int> categoryIds,
        CancellationToken cancellationToken = default)
    {
        if (categoryIds.Count == 0)
            return new Dictionary<int, int>();

        var counts = await Context.Posts
            .AsNoTracking()
            .Where(post => categoryIds.Contains(post.CategoryId))
            .GroupBy(post => post.CategoryId)
            .Select(group => new { CategoryId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return counts.ToDictionary(item => item.CategoryId, item => item.Count);
    }
}
