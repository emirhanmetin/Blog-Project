using Blog.Domain.Entities;

namespace Blog.Application.Abstractions.Persistence
{
    public interface ICategoryRepository : IRepository<Category>
    {
     
        Task<Category?> GetByNameAsync(
            string name,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Category>> GetAllOrderedByNameAsync(
            CancellationToken cancellationToken = default);
        Task<Category?> GetWithPostsAsync(
            int id,
            CancellationToken cancellationToken = default);

    }
}