using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Entities;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence.Repositories;

public class CategoryRepository
    : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(BlogDbContext context)
        : base(context)
    {
    }
    public async Task<Category?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .FirstOrDefaultAsync(
                c => c.Name.ToLower() == name.ToLower(),
                cancellationToken);
    }
    public async Task<IReadOnlyList<Category>> GetAllOrderedByNameAsync(
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }
    public async Task<Category?> GetWithPostsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(c => c.Posts)
            .FirstOrDefaultAsync(
                c => c.Id == id,
                cancellationToken);
    }
   
}