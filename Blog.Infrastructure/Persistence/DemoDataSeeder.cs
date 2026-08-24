using Blog.Application.Common.Identity;
using Blog.Domain.Common;
using Blog.Domain.Entities;
using Blog.Infrastructure.Identity;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Blog.Infrastructure.Persistence;

/// <summary>
/// Gosterime hazir baslangic icerigi. Idempotent: yazi tablosunda kayit
/// varsa hicbir sey yapmaz, bu yuzden her aciliste guvenle cagirilabilir.
/// </summary>
internal sealed class DemoDataSeeder
{
    private readonly BlogDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger _logger;

    public DemoDataSeeder(BlogDbContext context, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await _context.Posts.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            // Icerik zaten var; yalnizca sonradan eklenen kapak gorsellerini,
            // kategorileri ve yazilari tamamla. Kullanicinin kendi olusturdugu
            // icerige dokunulmaz.
            await BackfillCoverImagesAsync(cancellationToken);
            await EnsureMissingCategoriesAsync(cancellationToken);
            await AddMissingPostsAsync(cancellationToken);
            return;
        }

        _logger.LogInformation("Seeding demo content...");

        var authors = await EnsureAuthorsAsync();
        var categories = await SeedCategoriesAsync(cancellationToken);
        await SeedPostsAsync(categories, authors, cancellationToken);

        _logger.LogInformation("Demo content ready.");
    }

    /// <summary>
    /// Kapak gorseli olmayan demo yazilarina, basliktan eslestirerek gorsel
    /// atar. Yalnizca DemoContent'te tanimli basliklara dokunur ve zaten
    /// gorseli olan kaydi degistirmez.
    /// </summary>
    private async Task BackfillCoverImagesAsync(CancellationToken cancellationToken)
    {
        var byTitle = DemoContent.Posts
            .Where(post => post.ImageUrl is not null)
            .ToDictionary(post => post.Title, post => post.ImageUrl!);

        var titles = byTitle.Keys.ToArray();

        var posts = await _context.Posts
            .Where(post => post.ImageUrl == null && titles.Contains(post.Title))
            .ToListAsync(cancellationToken);

        if (posts.Count == 0)
            return;

        foreach (var post in posts)
            post.SetImageUrl(byTitle[post.Title]);

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Backfilled cover images for {Count} post(s).", posts.Count);
    }

    /// <summary>
    /// DemoContent'e sonradan eklenen kategorileri mevcut veritabanina tasir.
    /// </summary>
    /// <remarks>
    /// AddMissingPostsAsync, bir yazinin kategorisini veritabaninda BULAMAZSA
    /// o yaziyi sessizce atlar (bkz. asagidaki TryGetValue kontrolu). Bu
    /// metot AddMissingPostsAsync'ten ONCE calisir ki yeni bir kategoriye ait
    /// demo yazilar kategori yoklugu yuzunden kaybolmasin.
    /// </remarks>
    private async Task EnsureMissingCategoriesAsync(CancellationToken cancellationToken)
    {
        var existingNames = (await _context.Categories
                .Select(category => category.Name)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = DemoContent.Categories
            .Where(definition => !existingNames.Contains(definition.Name))
            .ToArray();

        if (missing.Length == 0)
            return;

        foreach (var definition in missing)
        {
            var category = new Category(
                definition.Name,
                definition.Description,
                SlugGenerator.Generate(definition.Name),
                definition.Icon);

            await _context.Categories.AddAsync(category, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Added {Count} new demo category row(s).", missing.Length);
    }

    /// <summary>
    /// DemoContent'e sonradan eklenen yazilari mevcut veritabanina tasir.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Seeder yalnizca bos bir veritabanini doldursaydi, ilk calistirmadan
    /// sonra gosterim icerigi eklemenin tek yolu veritabanini silmek olurdu;
    /// bu da kullanicinin kendi yazilarini ve yorumlarini goturur.
    /// </para>
    /// <para>
    /// Bu metot yalnizca EKSIK olani ekler. Var olan hicbir kaydi
    /// guncellemez ve silinmis kayitlari da "var" sayar: kullanicinin
    /// sildigi bir demo yazisi her aciliste geri gelmemelidir.
    /// </para>
    /// </remarks>
    private async Task AddMissingPostsAsync(CancellationToken cancellationToken)
    {
        var existing = await _context.Posts
            .IgnoreQueryFilters()
            .Select(post => new { post.Title, post.Slug })
            .ToListAsync(cancellationToken);

        var titles = existing.Select(item => item.Title).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var slugs = existing.Select(item => item.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Slug uzerinde benzersiz indeks var; basligi farkli ama slug'i
        // cakisan bir kayit eklemek veritabani hatasi verirdi.
        var missing = DemoContent.Posts
            .Where(definition =>
                !titles.Contains(definition.Title)
                && !slugs.Contains(SlugGenerator.Generate(definition.Title)))
            .ToArray();

        if (missing.Length == 0)
            return;

        var authors = await EnsureAuthorsAsync();
        var authorIds = authors.Values.ToArray();

        if (authorIds.Length == 0)
            return;

        // Ayni ada sahip iki kategori olusturulmus olabilir; ToDictionary
        // bu durumda patlar, gruplama patlamaz.
        var categories = (await _context.Categories.ToListAsync(cancellationToken))
            .GroupBy(category => category.Name)
            .ToDictionary(group => group.Key, group => group.First());

        // Ana sayfada tek bir vitrin alani var; zaten one cikan bir yazi
        // varsa yenisi one cikarilmaz.
        var featuredExists = await _context.Posts.AnyAsync(post => post.IsFeatured, cancellationToken);

        var now = DateTime.UtcNow;
        var created = new List<(Post Post, DemoPost Definition)>();

        for (var index = 0; index < missing.Length; index++)
        {
            var definition = missing[index];

            if (!categories.TryGetValue(definition.Category, out var category))
                continue;

            var post = new Post(
                definition.Title,
                definition.Content,
                definition.Summary,
                SlugGenerator.Generate(definition.Title),
                authorIds[index % authorIds.Length],
                category.Id,
                definition.ImageUrl);

            if (definition.IsFeatured && !featuredExists)
            {
                post.SetFeatured(true);
                featuredExists = true;
            }

            await _context.Posts.AddAsync(post, cancellationToken);
            created.Add((post, definition));
        }

        if (created.Count == 0)
            return;

        await _context.SaveChangesAsync(cancellationToken);

        // Tarih ve goruntulenme korumali setter'lara dokunmadan, EF'in
        // degisiklik izleyicisi uzerinden ayarlanir (SeedPostsAsync ile ayni
        // gerekce).
        for (var index = 0; index < created.Count; index++)
        {
            var (post, definition) = created[index];

            _context.Entry(post).Property(p => p.CreatedAt).CurrentValue =
                now.AddDays(-definition.DaysAgo).AddHours(-index);

            _context.Entry(post).Property(p => p.ViewCount).CurrentValue = definition.ViewCount;
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Added {Count} new demo post(s).", created.Count);
    }

    // -----------------------------------------------------------------------

    private async Task<Dictionary<string, string>> EnsureAuthorsAsync()
    {
        var definitions = new (string Email, string First, string Last)[]
        {
            ("emirhan@blog.com", "Emirhan", "Metin"),
            ("elif@blog.com", "Elif", "Yıldız"),
            ("burak@blog.com", "Burak", "Şahin")
        };

        var authors = new Dictionary<string, string>();

        foreach (var (email, first, last) in definitions)
        {
            var user = await _userManager.FindByEmailAsync(email);

            if (user is null)
            {
                user = new ApplicationUser(first, last, email);
                var result = await _userManager.CreateAsync(user, "Demo123*");

                if (!result.Succeeded)
                {
                    _logger.LogWarning(
                        "Demo author {Email} could not be created: {Errors}",
                        email,
                        string.Join(", ", result.Errors.Select(error => error.Description)));
                    continue;
                }

                await _userManager.AddToRoleAsync(user, Roles.Author);
            }

            authors[email] = user.Id;
        }

        // Hicbir demo yazari olusturulamadiysa admin'e dus.
        if (authors.Count == 0)
        {
            var admin = await _userManager.FindByEmailAsync("admin@blog.com");
            if (admin is not null)
                authors["admin@blog.com"] = admin.Id;
        }

        return authors;
    }

    private async Task<Dictionary<string, Category>> SeedCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = new Dictionary<string, Category>();

        foreach (var definition in DemoContent.Categories)
        {
            var category = new Category(
                definition.Name,
                definition.Description,
                SlugGenerator.Generate(definition.Name),
                definition.Icon);

            await _context.Categories.AddAsync(category, cancellationToken);
            categories[definition.Name] = category;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return categories;
    }

    private async Task SeedPostsAsync(
        Dictionary<string, Category> categories,
        Dictionary<string, string> authors,
        CancellationToken cancellationToken)
    {
        var authorIds = authors.Values.ToArray();
        if (authorIds.Length == 0)
            return;

        var now = DateTime.UtcNow;
        var definitions = DemoContent.Posts;

        var created = new List<(Post Post, DemoPost Definition)>();

        for (var index = 0; index < definitions.Length; index++)
        {
            var definition = definitions[index];

            if (!categories.TryGetValue(definition.Category, out var category))
                continue;

            var post = new Post(
                definition.Title,
                definition.Content,
                definition.Summary,
                SlugGenerator.Generate(definition.Title),
                authorIds[index % authorIds.Length],
                category.Id,
                definition.ImageUrl);

            post.SetFeatured(definition.IsFeatured);

            await _context.Posts.AddAsync(post, cancellationToken);
            created.Add((post, definition));
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Tarih ve goruntulenme, entity'nin korumali setter'larina dokunmadan
        // EF'in degisiklik izleyicisi uzerinden ayarlanir. Domain'e yalnizca
        // seed icin metot eklemek istemedik.
        for (var index = 0; index < created.Count; index++)
        {
            var (post, definition) = created[index];

            _context.Entry(post).Property(p => p.CreatedAt).CurrentValue =
                now.AddDays(-definition.DaysAgo).AddHours(-index);

            _context.Entry(post).Property(p => p.ViewCount).CurrentValue = definition.ViewCount;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await SeedCommentsAsync(created.Select(item => item.Post).ToList(), authorIds, now, cancellationToken);
    }

    private async Task SeedCommentsAsync(
        IReadOnlyList<Post> posts,
        string[] authorIds,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var texts = DemoContent.Comments;
        var comments = new List<Comment>();

        for (var index = 0; index < posts.Count; index++)
        {
            // Her yaziya 0-3 arasi yorum; ilk yazilar daha hareketli gorunsun.
            var commentCount = (index * 7 + 3) % 4;

            for (var offset = 0; offset < commentCount; offset++)
            {
                var text = texts[(index + offset) % texts.Length];
                var comment = new Comment(text, posts[index].Id, authorIds[(index + offset + 1) % authorIds.Length]);

                await _context.Comments.AddAsync(comment, cancellationToken);
                comments.Add(comment);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        for (var index = 0; index < comments.Count; index++)
        {
            _context.Entry(comments[index]).Property(c => c.CreatedAt).CurrentValue =
                now.AddDays(-(index % 20)).AddHours(-index);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}

internal sealed record DemoPost(
    string Title,
    string Summary,
    string Content,
    string Category,
    int DaysAgo,
    int ViewCount,
    bool IsFeatured = false,
    string? ImageUrl = null);

internal sealed record DemoCategory(string Name, string Description, string Icon);
