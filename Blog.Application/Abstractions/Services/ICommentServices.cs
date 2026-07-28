using Blog.Domain.Entities;

namespace Blog.Application.Services
{
    public interface ICommentService
    {
        
        Task<Comment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

       
        Task<IReadOnlyList<Comment>> GetByPostIdAsync(
            int postId,
            CancellationToken cancellationToken = default);

        
        Task<IReadOnlyList<Comment>> GetByAuthorIdAsync(
            string authorId,
            CancellationToken cancellationToken = default);

        
        Task<IReadOnlyList<Comment>> GetLatestCommentsAsync(
            int count,
            CancellationToken cancellationToken = default);

        
        Task<int> CreateAsync(
            string content,
            int postId,
            string authorId,
            CancellationToken cancellationToken = default);

        
        Task<bool> UpdateAsync(
            int id,
            string content,
            CancellationToken cancellationToken = default);

        
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

     
        Task<bool> DeleteAllByPostIdAsync(
            int postId,
            CancellationToken cancellationToken = default);
    }
}