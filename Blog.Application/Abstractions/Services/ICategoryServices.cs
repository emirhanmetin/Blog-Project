using Blog.Domain.Entities;

namespace Blog.Application.Services
{
    public interface ICategoryService
    {
      
        Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<Category?> GetByNameAsync(string name, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Category>> GetAllOrderedByNameAsync(
            CancellationToken cancellationToken = default);

        Task<Category?> GetWithPostsAsync(int id, CancellationToken cancellationToken = default);

        Task<int> CreateAsync(
            string name,
            string description,
            CancellationToken cancellationToken = default);

        Task<bool> UpdateAsync(
            int id,
            string name,
            string description,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

        Task<int> GetPostCountAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> CategoryNameExistsAsync(
            string name,
            CancellationToken cancellationToken = default);
    }
}