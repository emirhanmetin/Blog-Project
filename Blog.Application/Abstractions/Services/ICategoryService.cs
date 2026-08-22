using Blog.Application.DTOs;

namespace Blog.Application.Abstractions.Services;

public interface ICategoryService
{
    Task<CategoryDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<CategoryDTO?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryDTO>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryDTO>> GetAllOrderedByNameAsync(CancellationToken cancellationToken = default);

    Task<int> CreateAsync(CreateCategoryDTO request, CancellationToken cancellationToken = default);

    Task UpdateAsync(int id, UpdateCategoryDTO request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
