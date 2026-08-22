using Blog.Application.DTOs;
using Blog.Domain.Entities;

namespace Blog.Application.Mapping;

public static class CategoryMapper
{
    public static CategoryDTO ToDto(this Category category, int postCount) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        Slug = category.Slug,
        Icon = category.Icon,
        CreatedAt = category.CreatedAt,
        UpdatedAt = category.UpdatedAt,
        PostCount = postCount
    };

    public static IReadOnlyList<CategoryDTO> ToDtoList(
        this IEnumerable<Category> categories,
        IReadOnlyDictionary<int, int> postCounts)
    {
        return categories
            .Select(category => category.ToDto(postCounts.TryGetValue(category.Id, out var count) ? count : 0))
            .ToList();
    }
}
