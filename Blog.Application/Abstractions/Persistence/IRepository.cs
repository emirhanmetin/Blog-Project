using Blog.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Blog.Application.Abstractions.Persistence
{
    public interface IRepository<T> where T:BaseEntity
    {
        Task<T?> GetByIdAsync<T>(int id,CancellationToken cancellationToken);
        Task AddAsync(Task entity, CancellationToken cancellationToken);
        void update(T entity);
        void delete(T entity);
    }
}
