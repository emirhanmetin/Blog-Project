using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Common;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence.Repositories;

public class Repository<T> : IRepository<T>
    where T : BaseEntity
{
    protected readonly BlogDbContext Context;
    protected readonly DbSet<T> DbSet;

    public Repository(BlogDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    /// <summary>
    /// Takip edilen (tracked) bir nesne dondurur; guncelleme ve silme
    /// akislari degisiklik takibine ihtiyac duyar.
    /// FindAsync yerine sorgu kullaniliyor, cunku FindAsync global query
    /// filter'i (soft delete) uygulamaz ve silinmis kaydi geri dondurebilir.
    /// </summary>
    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);
    }

    /// <summary>Salt okuma; degisiklik takibi kapali.</summary>
    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await DbSet.AddAsync(entity, cancellationToken);
    }

    public void Update(T entity)
    {
        DbSet.Update(entity);
    }

    public void Delete(T entity)
    {
        DbSet.Remove(entity);
    }
}
