namespace Blog.Application.DTOs;

/// <summary>
/// Yonetici panelinin ozet gorunumu.
/// </summary>
public class DashboardDTO
{
    public int TotalPosts { get; init; }
    public int TotalComments { get; init; }
    public int TotalCategories { get; init; }
    public int TotalViews { get; init; }

    public IReadOnlyList<PostDTO> MostRead { get; init; } = [];
    public IReadOnlyList<CommentDTO> LatestComments { get; init; } = [];
    public IReadOnlyList<CategoryUsageDTO> CategoryUsage { get; init; } = [];
}

/// <summary>Kategori basina yazi sayisi.</summary>
public class CategoryUsageDTO
{
    public int CategoryId { get; init; }
    public string Name { get; init; } = null!;
    public int PostCount { get; init; }
}
