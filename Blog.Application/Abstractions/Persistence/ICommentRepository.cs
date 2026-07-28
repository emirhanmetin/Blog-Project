using Blog.Domain.Entities;

namespace Blog.Application.Abstractions.Persistence
{
    public interface ICommentRepository : IRepository<Comment>
    {
        Task<IReadOnlyList<Comment>> GetCommentsByPostIdAsync(
            int postId,
            CancellationToken cancellationToken = default);

        
   
        Task<IReadOnlyList<Comment>> GetCommentsByAuthorIdAsync(
            string authorId,
            CancellationToken cancellationToken = default);

        
        Task<IReadOnlyList<Comment>> GetLatestCommentsAsync(
            int count,
            CancellationToken cancellationToken = default);
    }
}