using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Entities;

namespace Blog.Application.Services
{
    public class CommentService : ICommentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICommentRepository _commentRepository;

        public CommentService(IUnitOfWork unitOfWork, ICommentRepository commentRepository)
        {
            _unitOfWork = unitOfWork;
            _commentRepository = commentRepository;
        }

        public async Task<Comment?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
            return await _commentRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<IReadOnlyList<Comment>> GetByPostIdAsync(
            int postId,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(postId, 0);
            return await _commentRepository.GetCommentsByPostIdAsync(postId, cancellationToken);
        }

        public async Task<IReadOnlyList<Comment>> GetByAuthorIdAsync(
            string authorId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(authorId);
            return await _commentRepository.GetCommentsByAuthorIdAsync(authorId, cancellationToken);
        }

        public async Task<IReadOnlyList<Comment>> GetLatestCommentsAsync(
            int count,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(count, 0);
            return await _commentRepository.GetLatestCommentsAsync(count, cancellationToken);
        }

        public async Task<int> CreateAsync(
            string content,
            int postId,
            string authorId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(content);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(postId, 0);
            ArgumentException.ThrowIfNullOrWhiteSpace(authorId);

            var post = await _unitOfWork.PostRepository.GetByIdAsync(postId, cancellationToken);
            if (post is null)
                throw new InvalidOperationException($"Post with ID {postId} not found.");

            var comment = new Comment(content, postId, authorId);
            await _commentRepository.AddAsync(comment, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return comment.Id;
        }

        public async Task<bool> UpdateAsync(
            int id,
            string content,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
            ArgumentException.ThrowIfNullOrWhiteSpace(content);

            var comment = await _commentRepository.GetByIdAsync(id, cancellationToken);
            if (comment is null)
                return false;

            comment.setContent(content);
            _commentRepository.Update(comment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

            var comment = await _commentRepository.GetByIdAsync(id, cancellationToken);
            if (comment is null)
                return false;

            comment.MarkAsDeleted();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> DeleteAllByPostIdAsync(
            int postId,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(postId, 0);

            var comments = await _commentRepository.GetCommentsByPostIdAsync(postId, cancellationToken);
            if (comments.Count == 0)
                return false;

            foreach (var comment in comments)
            {
                _commentRepository.Delete(comment);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}