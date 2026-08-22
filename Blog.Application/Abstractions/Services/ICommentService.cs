using Blog.Application.DTOs;

namespace Blog.Application.Abstractions.Services;

public interface ICommentService
{
    Task<CommentDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentDTO>> GetByPostIdAsync(int postId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentDTO>> GetByAuthorIdAsync(string authorId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentDTO>> GetLatestCommentsAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>Olusturulan yorumun kimligini dondurur. Yazar, ICurrentUser'dan alinir.</summary>
    Task<int> CreateAsync(CreateCommentDTO request, CancellationToken cancellationToken = default);

    Task UpdateAsync(int id, UpdateCommentDTO request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
