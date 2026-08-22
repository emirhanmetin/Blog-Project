using Blog.Application.Abstractions.Identity;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Services;
using Blog.Application.Common.Exceptions;
using Blog.Application.Common.Identity;
using Blog.Application.DTOs;
using Blog.Application.Mapping;
using Blog.Domain.Common;
using Blog.Domain.Entities;

namespace Blog.Application.Services;

public class PostService : IPostService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IUserLookupService _userLookup;

    public PostService(
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IUserLookupService userLookup)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _userLookup = userLookup;
    }

    public async Task<PostDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

        var post = await _unitOfWork.PostRepository.GetByIdAsync(id, cancellationToken);
        return post is null ? null : await MapOneAsync(post, includeContent: true, cancellationToken);
    }

    public async Task<PostDTO?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var post = await _unitOfWork.PostRepository.GetBySlugAsync(slug, cancellationToken);
        if (post is null)
            return null;

        await _unitOfWork.PostRepository.IncrementViewCountAsync(post.Id, cancellationToken);
        post.IncrementViewCount(); // donen DTO guncel sayiyi gostersin

        return await MapOneAsync(post, includeContent: true, cancellationToken);
    }

    public async Task<PostDTO?> GetForReadingAsync(string slug, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var post = await _unitOfWork.PostRepository.GetBySlugAsync(slug, cancellationToken);

        // GetBySlugAsync'ten tek farki: sayac artmaz.
        return post is null ? null : await MapOneAsync(post, includeContent: true, cancellationToken);
    }

    public async Task<PagedResult<PostDTO>> GetPagedAsync(
        PageRequest page,
        int? categoryId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(page);

        var (items, totalCount) = await _unitOfWork.PostRepository.GetPagedAsync(
            page, categoryId, search, cancellationToken);

        var dtos = await MapManyAsync(items, includeContent: false, cancellationToken);

        return PagedResult<PostDTO>.Create(dtos, page.Page, page.PageSize, totalCount);
    }

    public async Task<IReadOnlyList<PostDTO>> GetLatestPostsAsync(int count, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(count, 0);

        var posts = await _unitOfWork.PostRepository.GetLatestPostsAsync(count, cancellationToken);
        return await MapManyAsync(posts, includeContent: false, cancellationToken);
    }

    public async Task<IReadOnlyList<PostDTO>> GetPopularPostsAsync(int count, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(count, 0);

        var posts = await _unitOfWork.PostRepository.GetPopularPostsAsync(count, cancellationToken);
        return await MapManyAsync(posts, includeContent: false, cancellationToken);
    }

    public async Task<PostDTO?> GetFeaturedPostAsync(CancellationToken cancellationToken = default)
    {
        var post = await _unitOfWork.PostRepository.GetFeaturedPostAsync(cancellationToken);
        return post is null ? null : await MapOneAsync(post, includeContent: false, cancellationToken);
    }

    public async Task<IReadOnlyList<PostDTO>> GetPostsByCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(categoryId, 0);

        var posts = await _unitOfWork.PostRepository.GetPostsByCategoryAsync(categoryId, cancellationToken);
        return await MapManyAsync(posts, includeContent: false, cancellationToken);
    }

    public async Task<int> CreateAsync(CreatePostDTO request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Yazar kimligi istek govdesinden DEGIL, dogrulanmis kimlikten gelir;
        // baskasi adina yazi acmak mumkun degildir.
        var authorId = RequireCurrentUserId();

        if (await _unitOfWork.CategoryRepository.GetByIdAsync(request.CategoryId, cancellationToken) is null)
            throw NotFoundException.For("Kategori", request.CategoryId);

        var slug = await BuildUniqueSlugAsync(request.Title, null, cancellationToken);

        var post = new Post(
            request.Title,
            request.Content,
            request.Summary,
            slug,
            authorId,
            request.CategoryId,
            request.ImageUrl);

        await _unitOfWork.PostRepository.AddAsync(post, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return post.Id;
    }

    public async Task UpdateAsync(int id, UpdatePostDTO request, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
        ArgumentNullException.ThrowIfNull(request);

        var post = await _unitOfWork.PostRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Yazı", id);

        // Kimlik dogrulama "kim oldugunu biliyorum" der; yetkilendirme
        // "bunu yapmaya hakkin var" der. [Authorize] yalnizca ilkini saglar.
        EnsureCanModify(post.AuthorId, "Yalnızca kendi yazınızı düzenleyebilirsiniz.");

        if (await _unitOfWork.CategoryRepository.GetByIdAsync(request.CategoryId, cancellationToken) is null)
            throw NotFoundException.For("Kategori", request.CategoryId);

        post.SetTitle(request.Title);
        post.SetContent(request.Content);
        post.SetSummary(request.Summary);
        post.SetCategory(request.CategoryId);
        post.SetImageUrl(request.ImageUrl);
        post.SetSlug(await BuildUniqueSlugAsync(request.Title, id, cancellationToken));
        post.MarkAsUpdated();

        _unitOfWork.PostRepository.Update(post);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

        var post = await _unitOfWork.PostRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Yazı", id);

        EnsureCanModify(post.AuthorId, "Yalnızca kendi yazınızı silebilirsiniz.");

        post.MarkAsDeleted();

        _unitOfWork.PostRepository.Update(post);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // -----------------------------------------------------------------------
    // Yetkilendirme
    // -----------------------------------------------------------------------

    private string RequireCurrentUserId() =>
        _currentUser.UserId
        ?? throw new ForbiddenAccessException("Bu işlem için giriş yapmanız gerekir.");

    private void EnsureCanModify(string ownerId, string message)
    {
        if (CanModify(ownerId))
            return;

        throw new ForbiddenAccessException(message);
    }

    private bool CanModify(string ownerId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return false;

        return string.Equals(ownerId, userId, StringComparison.Ordinal)
            || _currentUser.IsInRole(Roles.Admin);
    }

    // -----------------------------------------------------------------------
    // Yardimcilar
    // -----------------------------------------------------------------------

    /// <summary>
    /// Basliktan slug uretir; cakisma varsa sonuna artan bir sayi ekler.
    /// Boylece ayni baslikta iki yazi acmak hata vermez.
    /// </summary>
    private async Task<string> BuildUniqueSlugAsync(
        string title,
        int? excludingPostId,
        CancellationToken cancellationToken)
    {
        var baseSlug = SlugGenerator.Generate(title);
        var candidate = baseSlug;
        var suffix = 2;

        while (await _unitOfWork.PostRepository.SlugExistsAsync(candidate, excludingPostId, cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private async Task<PostDTO> MapOneAsync(Post post, bool includeContent, CancellationToken cancellationToken)
    {
        var results = await MapManyAsync([post], includeContent, cancellationToken);
        return results[0];
    }

    private async Task<IReadOnlyList<PostDTO>> MapManyAsync(
        IReadOnlyList<Post> posts,
        bool includeContent,
        CancellationToken cancellationToken)
    {
        if (posts.Count == 0)
            return [];

        // Yorum sayilari ve yazar adlari: yazi basina degil, tek seferde.
        var commentCounts = await _unitOfWork.PostRepository.GetCommentCountsAsync(
            posts.Select(post => post.Id).ToArray(), cancellationToken);

        var authorNames = await _userLookup.GetDisplayNamesAsync(
            posts.Select(post => post.AuthorId).Distinct().ToArray(), cancellationToken);

        return posts
            .Select(post => post.ToDto(
                commentCount: commentCounts.TryGetValue(post.Id, out var count) ? count : 0,
                authorName: authorNames.TryGetValue(post.AuthorId, out var name) ? name : "Bilinmeyen yazar",
                canEdit: CanModify(post.AuthorId),
                includeContent: includeContent))
            .ToList();
    }
}
