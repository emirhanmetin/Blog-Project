using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Entities;

namespace Blog.Application.Services
{
    public class PostService : IPostService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPostRepository _postRepository;
        private readonly ICategoryRepository _categoryRepository;

        public PostService(IUnitOfWork unitOfWork, IPostRepository postRepository, ICategoryRepository categoryRepository)
        {
            _unitOfWork = unitOfWork;
            _postRepository = postRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<Post?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
            return await _postRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<Post?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(slug);
            return await _postRepository.GetBySlugAsync(slug, cancellationToken);
        }

        public async Task<IReadOnlyList<Post>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _postRepository.GetAllAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Post>> GetLatestPostsAsync(
            int count,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(count, 0);
            return await _postRepository.GetLatestPostsAsync(count, cancellationToken);
        }

        public async Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(
            int categoryId,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(categoryId, 0);
            return await _postRepository.GetPostsByCategoryAsync(categoryId, cancellationToken);
        }

        public async Task<int> CreateAsync(
            string title,
            string content,
            string slug,
            string authorId,
            int categoryId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(content);
            ArgumentException.ThrowIfNullOrWhiteSpace(slug);
            ArgumentException.ThrowIfNullOrWhiteSpace(authorId);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(categoryId, 0);

            var category = await _unitOfWork.CategoryRepository.GetByIdAsync(categoryId, cancellationToken);
            if (category is null)
                throw new InvalidOperationException($"Category with ID {categoryId} not found.");

            var existingPost = await _postRepository.GetBySlugAsync(slug, cancellationToken);
            if (existingPost is not null)
                throw new InvalidOperationException($"A post with slug '{slug}' already exists.");

            var post = new Post(title, content, slug, authorId, categoryId);
            await _postRepository.AddAsync(post, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return post.Id;
        }

        public async Task<bool> UpdateAsync(
            int id,
            string title,
            string content,
            string slug,
            int categoryId,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(content);
            ArgumentException.ThrowIfNullOrWhiteSpace(slug);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(categoryId, 0);

            var post = await _postRepository.GetByIdAsync(id, cancellationToken);
            if (post is null)
                return false;

            var category = await _unitOfWork.CategoryRepository.GetByIdAsync(categoryId, cancellationToken);
            if (category is null)
                throw new InvalidOperationException($"Category with ID {categoryId} not found.");

            if (post.Slug != slug)
            {
                var existingPost = await _postRepository.GetBySlugAsync(slug, cancellationToken);
                if (existingPost is not null)
                    throw new InvalidOperationException($"A post with slug '{slug}' already exists.");
            }

            post.SetTitle(title);
            post.SetContent(content);
            post.SetSlug(slug);

            _postRepository.Update(post);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

            var post = await _postRepository.GetByIdAsync(id, cancellationToken);
            if (post is null)
                return false;

            post.MarkAsDeleted();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> AddCommentAsync(
            int postId,
            string content,
            string authorId,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(postId, 0);
            ArgumentException.ThrowIfNullOrWhiteSpace(content);
            ArgumentException.ThrowIfNullOrWhiteSpace(authorId);

            var post = await _postRepository.GetByIdAsync(postId, cancellationToken);
            if (post is null)
                return false;

            var comment = new Comment(content, postId, authorId);
            post.AddComment(comment);

            _postRepository.Update(post);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<int> GetCommentCountAsync(int postId, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(postId, 0);

            var comments = await _unitOfWork.CommentRepository.GetCommentsByPostIdAsync(postId, cancellationToken);
            return comments.Count;
        }
    }
}