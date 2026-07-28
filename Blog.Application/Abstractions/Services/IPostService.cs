using Blog.Domain.Entities;

namespace Blog.Application.Services
{
    public interface IPostService
    {

        Task<Post?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<Post?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Post>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Post>> GetLatestPostsAsync(
            int count,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(
            int categoryId,
            CancellationToken cancellationToken = default);


        Task<int> CreateAsync(
            string title,
            string content,
            string slug,
            string authorId,
            int categoryId,
            CancellationToken cancellationToken = default);

        Task<bool> UpdateAsync(
            int id,
            string title,
            string content,
            string slug,
            int categoryId,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> AddCommentAsync(
            int postId,
            string content,
            string authorId,
            CancellationToken cancellationToken = default);

        Task<int> GetCommentCountAsync(int postId, CancellationToken cancellationToken = default);
    }
}