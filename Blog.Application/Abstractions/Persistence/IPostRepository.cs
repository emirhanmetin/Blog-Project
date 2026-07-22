
using Blog.Domain.Entities;
namespace Blog.Application.Abstractions.Persistence
{
    internal interface IPostRepository : IRepository<Post>
    {
        Task<Post?> GetBySlugAsync(string slug, CancellationToken cancellationToken=default);
        Task<IReadOnlyList<Post >> GetLatestPostAsync(int count, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);
    }
}
