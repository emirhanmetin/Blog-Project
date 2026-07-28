using Blog.Domain.Common;

namespace Blog.Application.Abstractions.Persistence
{
    public interface IRepository<T> where T : BaseEntity
    {
        Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task AddAsync(T entity, CancellationToken cancellationToken = default);
        void Update(T entity);
        void Delete(T entity);
        Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}