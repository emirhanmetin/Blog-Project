
using Blog.Domain.Entities;
namespace Blog.Application.Abstractions.Persistence
{
    public interface IPostRepository : IRepository<Post>
    {
        Task<Post?> GetBySlugAsync(string slug, CancellationToken cancellationToken=default);
        Task<IReadOnlyList<Post >> GetLatestPostsAsync(int count, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);
    }
}
