using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Services;
using Blog.Application.Common.Exceptions;
using Blog.Application.DTOs;
using Blog.Application.Mapping;
using Blog.Domain.Common;
using Blog.Domain.Entities;

namespace Blog.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<CategoryDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

        var category = await _unitOfWork.CategoryRepository.GetByIdAsync(id, cancellationToken);
        return category is null ? null : await MapOneAsync(category, cancellationToken);
    }

    public async Task<CategoryDTO?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var category = await _unitOfWork.CategoryRepository.GetBySlugAsync(slug, cancellationToken);
        return category is null ? null : await MapOneAsync(category, cancellationToken);
    }

    public async Task<IReadOnlyList<CategoryDTO>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _unitOfWork.CategoryRepository.GetAllAsync(cancellationToken);
        return await MapManyAsync(categories, cancellationToken);
    }

    public async Task<IReadOnlyList<CategoryDTO>> GetAllOrderedByNameAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _unitOfWork.CategoryRepository.GetAllOrderedByNameAsync(cancellationToken);
        return await MapManyAsync(categories, cancellationToken);
    }

    public async Task<int> CreateAsync(CreateCategoryDTO request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (await _unitOfWork.CategoryRepository.NameExistsAsync(request.Name, null, cancellationToken))
            throw new ConflictException($"'{request.Name}' adında bir kategori zaten var.");

        var slug = await BuildUniqueSlugAsync(request.Name, null, cancellationToken);
        var category = new Category(request.Name, request.Description, slug, request.Icon);

        await _unitOfWork.CategoryRepository.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return category.Id;
    }

    public async Task UpdateAsync(int id, UpdateCategoryDTO request, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
        ArgumentNullException.ThrowIfNull(request);

        var category = await _unitOfWork.CategoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Kategori", id);

        if (await _unitOfWork.CategoryRepository.NameExistsAsync(request.Name, id, cancellationToken))
            throw new ConflictException($"'{request.Name}' adında bir kategori zaten var.");

        category.SetName(request.Name);
        category.SetDescription(request.Description);
        category.SetIcon(request.Icon);
        category.SetSlug(await BuildUniqueSlugAsync(request.Name, id, cancellationToken));
        category.MarkAsUpdated();

        _unitOfWork.CategoryRepository.Update(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);

        var category = await _unitOfWork.CategoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.For("Kategori", id);

        // Yazisi olan kategori silinemez: Post -> Category iliskisi
        // DeleteBehavior.Restrict ile tanimli ve kategorisiz yazi anlamsizdir.
        var counts = await _unitOfWork.CategoryRepository.GetPostCountsAsync([id], cancellationToken);
        if (counts.TryGetValue(id, out var postCount) && postCount > 0)
            throw new ConflictException($"'{category.Name}' kategorisinde {postCount} yazı var, silinemez.");

        category.MarkAsDeleted();

        _unitOfWork.CategoryRepository.Update(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> BuildUniqueSlugAsync(
        string name,
        int? excludingCategoryId,
        CancellationToken cancellationToken)
    {
        var baseSlug = SlugGenerator.Generate(name);
        var candidate = baseSlug;
        var suffix = 2;

        while (await _unitOfWork.CategoryRepository.SlugExistsAsync(candidate, excludingCategoryId, cancellationToken))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private async Task<CategoryDTO> MapOneAsync(Category category, CancellationToken cancellationToken)
    {
        var counts = await _unitOfWork.CategoryRepository.GetPostCountsAsync([category.Id], cancellationToken);
        return category.ToDto(counts.TryGetValue(category.Id, out var count) ? count : 0);
    }

    private async Task<IReadOnlyList<CategoryDTO>> MapManyAsync(
        IReadOnlyList<Category> categories,
        CancellationToken cancellationToken)
    {
        if (categories.Count == 0)
            return [];

        // Tek sorgu. Onceki surumde kategori basina bir GetWithPostsAsync
        // cagrilip tum yazi satirlari bellege cekiliyordu (N+1).
        var counts = await _unitOfWork.CategoryRepository.GetPostCountsAsync(
            categories.Select(category => category.Id).ToArray(),
            cancellationToken);

        return categories.ToDtoList(counts);
    }
}
