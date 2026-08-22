using Blog.Application.Abstractions.Persistence;
using Blog.Infrastructure.Persistence.Context;

namespace Blog.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository'ler DI'dan enjekte edilir; hepsi ayni scoped BlogDbContext
/// ornegini paylasir. Onceki surumde UnitOfWork repository'leri "new" ile
/// kendisi uretiyordu, bu yuzden bir servise enjekte edilen IPostRepository
/// ile unitOfWork.PostRepository farkli nesnelerdi.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly BlogDbContext _context;

    public UnitOfWork(
        BlogDbContext context,
        IPostRepository postRepository,
        ICommentRepository commentRepository,
        ICategoryRepository categoryRepository)
    {
        _context = context;
        PostRepository = postRepository;
        CommentRepository = commentRepository;
        CategoryRepository = categoryRepository;
    }

    public IPostRepository PostRepository { get; }
    public ICommentRepository CommentRepository { get; }
    public ICategoryRepository CategoryRepository { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);

    // DisposeAsync bilincli olarak yok: DbContext'in sahibi DI konteyneri.
}
