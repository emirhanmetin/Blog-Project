using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Entities;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence.Repositories;

public class PostRepository
    : Repository<Post>, IPostRepository
{
    public PostRepository(BlogDbContext context)
        : base(context)
    {
    }

    public async Task<Post?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(x => x.Category)
            .FirstOrDefaultAsync(
                x => x.Slug == slug,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Post>> GetLatestPostsAsync(
        int count,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .OrderByDescending(x => x.CreatedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(
        int categoryId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(x => x.CategoryId == categoryId)
            .ToListAsync(cancellationToken);
    }
}