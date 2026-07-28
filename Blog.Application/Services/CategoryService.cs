using Blog.Application.Abstractions.Persistence;
using Blog.Domain.Entities;

namespace Blog.Application.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(IUnitOfWork unitOfWork, ICategoryRepository categoryRepository)
        {
            _unitOfWork = unitOfWork;
            _categoryRepository = categoryRepository;
        }

        public async Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
            return await _categoryRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<Category?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            return await _categoryRepository.GetByNameAsync(name, cancellationToken);
        }

        public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _categoryRepository.GetAllAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Category>> GetAllOrderedByNameAsync(
            CancellationToken cancellationToken = default)
        {
            return await _categoryRepository.GetAllOrderedByNameAsync(cancellationToken);
        }

        public async Task<Category?> GetWithPostsAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
            return await _categoryRepository.GetWithPostsAsync(id, cancellationToken);
        }

        public async Task<int> CreateAsync(
            string name,
            string description,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);

            var existingCategory = await _categoryRepository.GetByNameAsync(name, cancellationToken);
            if (existingCategory is not null)
                throw new InvalidOperationException($"A category with name '{name}' already exists.");

            var category = new Category(name, description);
            await _categoryRepository.AddAsync(category, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return category.Id;
        }

        public async Task<bool> UpdateAsync(
            int id,
            string name,
            string description,
            CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);

            var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
            if (category is null)
                return false;

            if (category.Name != name)
            {
                var existingCategory = await _categoryRepository.GetByNameAsync(name, cancellationToken);
                if (existingCategory is not null)
                    throw new InvalidOperationException($"A category with name '{name}' already exists.");
            }

            category.SetName(name);
            category.SetDescription(description);

            _categoryRepository.Update(category);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

            var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
            if (category is null)
                return false;

            category.MarkAsDeleted();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<int> GetPostCountAsync(int id, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

            var category = await _categoryRepository.GetWithPostsAsync(id, cancellationToken);
            if (category is null)
                return 0;

            return category.Posts.Count;
        }

        public async Task<bool> CategoryNameExistsAsync(
            string name,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            var category = await _categoryRepository.GetByNameAsync(name, cancellationToken);
            return category is not null;
        }
    }
}