using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Entities;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Persistence.Repositories;

public class CommentRepository
    : Repository<Comment>, ICommentRepository
{
    public CommentRepository(BlogDbContext context)
        : base(context)
    {
    }
    public async Task<IReadOnlyList<Comment>> GetCommentsByPostIdAsync(
        int postId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(c => c.PostId == postId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }
    public async Task<IReadOnlyList<Comment>> GetCommentsByAuthorIdAsync(
        string authorId,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(c => c.AuthorId == authorId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }
    public async Task<IReadOnlyList<Comment>> GetLatestCommentsAsync(
        int count,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .OrderByDescending(c => c.CreatedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }
}