using Blog.Application.Abstractions.Persistence;
using Blog.Application.DTOs;
using Blog.Domain.Entities;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence.Repositories;

public class PostRepository : Repository<Post>, IPostRepository
{
    public PostRepository(BlogDbContext context) : base(context)
    {
    }

    // Kategori her okuma sorgusunda Include edilir: PostDTO.CategoryName
    // bunu gerektiriyor ve aksi halde arayuz bos kategori adi gosterirdi.
    public override async Task<Post?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(post => post.Category)
            .FirstOrDefaultAsync(post => post.Id == id, cancellationToken);
    }

    public override async Task<IReadOnlyList<Post>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await ReadQuery()
            .OrderByDescending(post => post.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Post?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await ReadQuery()
            .FirstOrDefaultAsync(post => post.Slug == slug, cancellationToken);
    }

    public async Task<(IReadOnlyList<Post> Items, int TotalCount)> GetPagedAsync(
        PageRequest page,
        int? categoryId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = ReadQuery();

        if (categoryId is > 0)
            query = query.Where(post => post.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(post =>
                EF.Functions.Like(post.Title, $"%{term}%")
                || EF.Functions.Like(post.Summary, $"%{term}%"));
        }

        // Sayim ve sayfa ayni filtreyi paylasir; toplam olmadan arayuz
        // sayfalama kontrollerini ciziemez.
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Post>> GetLatestPostsAsync(int count, CancellationToken cancellationToken = default)
    {
        return await ReadQuery()
            .OrderByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.Id)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Post>> GetPopularPostsAsync(int count, CancellationToken cancellationToken = default)
    {
        return await ReadQuery()
            .OrderByDescending(post => post.ViewCount)
            .ThenByDescending(post => post.CreatedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// One cikan olarak isaretlenmis yazi; yoksa en yeni yazi. Boylece
    /// ana sayfa hicbir kosulda bos bir hero alaniyla acilmaz.
    /// </summary>
    public async Task<Post?> GetFeaturedPostAsync(CancellationToken cancellationToken = default)
    {
        return await ReadQuery()
            .OrderByDescending(post => post.IsFeatured)
            .ThenByDescending(post => post.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return await ReadQuery()
            .Where(post => post.CategoryId == categoryId)
            .OrderByDescending(post => post.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetTotalViewCountAsync(CancellationToken cancellationToken = default)
    {
        // SumAsync bos kumede 0 doner; ayrica kontrol gerekmiyor.
        return await DbSet
            .AsNoTracking()
            .SumAsync(post => post.ViewCount, cancellationToken);
    }

    /// <summary>
    /// Slug'in kullanimda olup olmadigini soyler. SILINMIS yazilari da sayar.
    /// </summary>
    /// <remarks>
    /// IgnoreQueryFilters burada zorunludur ve sebebi somut bir hatadir:
    /// soft delete edilen satir tabloda kalir ve Slug sutunundaki benzersiz
    /// indeks FILTRESIZDIR — yani silinmis satirlari da kapsar. Global query
    /// filter yuzunden bu metot silinmis yaziyi goremeseydi "slug bos" derdi,
    /// ardindan INSERT indeksi ihlal eder ve kullanici 500 alirdi. Yani bir
    /// yaziyi silip ayni baslikla yenisini acmak uygulamayi kirardi.
    ///
    /// Alternatif, indekse [IsDeleted] = 0 filtresi eklemekti (slug'in geri
    /// kullanilabilmesi). Tercih edilmedi: silinmis bir yazinin adresi
    /// baskasina devredilirse eski baglantilar sessizce yanlis icerige
    /// gider. Slug'in kalici olarak rezerve kalmasi daha dogru bir davranis.
    /// </remarks>
    public async Task<bool> SlugExistsAsync(
        string slug,
        int? excludingPostId = null,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                post => post.Slug == slug && (excludingPostId == null || post.Id != excludingPostId),
                cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetCommentCountsAsync(
        IReadOnlyCollection<int> postIds,
        CancellationToken cancellationToken = default)
    {
        if (postIds.Count == 0)
            return new Dictionary<int, int>();

        // Tek GROUP BY sorgusu. Comment uzerindeki global query filter
        // silinmis yorumlari zaten disarida birakir.
        var counts = await Context.Comments
            .AsNoTracking()
            .Where(comment => postIds.Contains(comment.PostId))
            .GroupBy(comment => comment.PostId)
            .Select(group => new { PostId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return counts.ToDictionary(item => item.PostId, item => item.Count);
    }

    /// <summary>
    /// Tek UPDATE ile artirim. Kaydi cekip ViewCount++ yapip geri yazmak
    /// es zamanli iki okumada bir artisin kaybolmasina yol acardi.
    /// </summary>
    public async Task IncrementViewCountAsync(int postId, CancellationToken cancellationToken = default)
    {
        await DbSet
            .Where(post => post.Id == postId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(post => post.ViewCount, post => post.ViewCount + 1),
                cancellationToken);
    }

    private IQueryable<Post> ReadQuery() =>
        DbSet.AsNoTracking().Include(post => post.Category);
}
