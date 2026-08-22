using Blog.Application.Abstractions.Identity;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Services;
using Blog.Application.Common.Exceptions;
using Blog.Application.Common.Identity;
using Blog.Application.DTOs;
using Blog.Application.Mapping;
using Blog.Domain.Entities;

namespace Blog.Application.Services;

public class CommentService : ICommentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IUserLookupService _userLookup;

    public CommentService(
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IUserLookupService userLookup)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _userLookup = userLookup;
    }

    public async Task<CommentDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

        var comment = await _unitOfWork.CommentRepository.GetByIdAsync(id, cancellationToken);
        if (comment is null)
            return null;

        var results = await MapManyAsync([comment], cancellationToken);
        return results[0];
    }

    public async Task<IReadOnlyList<CommentDTO>> GetByPostIdAsync(int postId, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(postId, 0);

        var comments = await _unitOfWork.CommentRepository.GetCommentsByPostIdAsync(postId, cancellationToken);
        return await MapManyAsync(comments, cancellationToken);
    }

    public async Task<IReadOnlyList<CommentDTO>> GetByAuthorIdAsync(string authorId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(authorId);

        var comments = await _unitOfWork.CommentRepository.GetCommentsByAuthorIdAsync(authorId, cancellationToken);
        return await MapManyAsync(comments, cancellationToken);
    }

    public async Task<IReadOnlyList<CommentDTO>> GetLatestCommentsAsync(int count, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(count, 0);

        var comments = await _unitOfWork.CommentRepository.GetLatestCommentsAsync(count, cancellationToken);
        return await MapManyAsync(comments, cancellationToken);
    }

    public async Task<int> CreateAsync(CreateCommentDTO request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var authorId = RequireCurrentUserId();

        if (await _unitOfWork.PostRepository.GetByIdAsync(request.PostId, cancellationToken) is null)
            throw NotFoundException.For("Yazı", request.PostId);

        var comment = new Comment(request.Content, request.PostId, authorId);

        await _unitOfWork.CommentRepository.AddAsync(comment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return comment.Id;
    }

    public async Task UpdateAsync(int id, UpdateCommentDTO request, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
        ArgumentNullException.ThrowIfNull(request);

        var comment = await _unitOfWork.CommentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Yorum", id);

        // Duzenleme yalnizca yorum sahibine (veya Admin'e) acik. Yazi sahibi
        // baskasinin yorumunu DUZENLEYEMEZ; yalnizca silebilir (moderasyon).
        if (!IsOwnerOrAdmin(comment.AuthorId))
            throw new ForbiddenAccessException("Yalnızca kendi yorumunuzu düzenleyebilirsiniz.");

        comment.SetContent(request.Content);
        comment.MarkAsUpdated();

        _unitOfWork.CommentRepository.Update(comment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

        var comment = await _unitOfWork.CommentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Yorum", id);

        if (!await CanDeleteAsync(comment, cancellationToken))
            throw new ForbiddenAccessException("Bu yorumu silme yetkiniz yok.");

        comment.MarkAsDeleted();

        _unitOfWork.CommentRepository.Update(comment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // -----------------------------------------------------------------------
    // Yetkilendirme
    // -----------------------------------------------------------------------

    private string RequireCurrentUserId() =>
        _currentUser.UserId
        ?? throw new ForbiddenAccessException("Bu işlem için giriş yapmanız gerekir.");

    private bool IsOwnerOrAdmin(string ownerId)
    {
        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return false;

        return string.Equals(ownerId, userId, StringComparison.Ordinal)
            || _currentUser.IsInRole(Roles.Admin);
    }

    /// <summary>
    /// Yorumu sahibi, Admin veya yorumun altinda bulundugu yazinin sahibi
    /// silebilir. Son kural moderasyon icindir: kendi yazisinin altindaki
    /// istenmeyen yorumu yazar temizleyebilmelidir.
    /// </summary>
    private async Task<bool> CanDeleteAsync(Comment comment, CancellationToken cancellationToken)
    {
        if (IsOwnerOrAdmin(comment.AuthorId))
            return true;

        var userId = _currentUser.UserId;
        if (string.IsNullOrEmpty(userId))
            return false;

        var post = await _unitOfWork.PostRepository.GetByIdAsync(comment.PostId, cancellationToken);
        return post is not null && string.Equals(post.AuthorId, userId, StringComparison.Ordinal);
    }

    private async Task<IReadOnlyList<CommentDTO>> MapManyAsync(
        IReadOnlyList<Comment> comments,
        CancellationToken cancellationToken)
    {
        if (comments.Count == 0)
            return [];

        var authorNames = await _userLookup.GetDisplayNamesAsync(
            comments.Select(comment => comment.AuthorId).Distinct().ToArray(), cancellationToken);

        return comments
            .Select(comment => comment.ToDto(
                authorName: authorNames.TryGetValue(comment.AuthorId, out var name) ? name : "Bilinmeyen kullanıcı",
                canEdit: IsOwnerOrAdmin(comment.AuthorId)))
            .ToList();
    }
}
