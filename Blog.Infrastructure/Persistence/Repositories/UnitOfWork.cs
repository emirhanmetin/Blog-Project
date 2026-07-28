using Blog.Application.Abstractions.Persistence;
using Blog.Infrastructure.Persistence.Context;

namespace Blog.Infrastructure.Persistence.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly BlogDbContext _context;
        private IPostRepository? _postRepository;
        private ICommentRepository? _commentRepository;
        private ICategoryRepository? _categoryRepository;

        public UnitOfWork(BlogDbContext context)
        {
            _context = context;
        }

        public IPostRepository PostRepository =>
            _postRepository ??= new PostRepository(_context);

        public ICommentRepository CommentRepository =>
            _commentRepository ??= new CommentRepository(_context);

        public ICategoryRepository CategoryRepository =>
            _categoryRepository ??= new CategoryRepository(_context);

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            await _context.DisposeAsync();
            GC.SuppressFinalize(this);
        }
    }
}