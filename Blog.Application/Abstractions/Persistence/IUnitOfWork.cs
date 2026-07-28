

namespace Blog.Application.Abstractions.Persistence
{
    public interface IUnitOfWork:IAsyncDisposable
    {
        IPostRepository PostRepository { get; }
        ICommentRepository CommentRepository { get; }
        ICategoryRepository CategoryRepository { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);//This method turns a number of executed process

    }
}
