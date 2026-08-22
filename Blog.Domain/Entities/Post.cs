using Blog.Domain.Common;

namespace Blog.Domain.Entities;

public class Post : BaseEntity
{
    private readonly List<Comment> _comments = new();

    private Post() { }

    public Post(
        string title,
        string content,
        string summary,
        string slug,
        string authorId,
        int categoryId,
        string? imageUrl = null)
    {
        SetTitle(title);
        SetContent(content);
        SetSummary(summary);
        SetSlug(slug);
        SetAuthor(authorId);
        SetCategory(categoryId);
        SetImageUrl(imageUrl);
    }

    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;

    /// <summary>Kart ve liste gorunumlerinde gosterilen kisa ozet.</summary>
    public string Summary { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;
    public string AuthorId { get; private set; } = string.Empty;
    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;

    /// <summary>Kapak gorseli adresi. Bos birakilabilir; arayuz o zaman uretilmis bir kapak gosterir.</summary>
    public string? ImageUrl { get; private set; }

    public int ViewCount { get; private set; }

    /// <summary>Ana sayfada "One Cikan Yazi" alaninda gosterilir.</summary>
    public bool IsFeatured { get; private set; }

    public IReadOnlyCollection<Comment> Comments => _comments.AsReadOnly();

    public void SetTitle(string title) =>
        Title = string.IsNullOrWhiteSpace(title)
            ? throw new ArgumentException("Title cannot be empty or whitespace.", nameof(title))
            : title.Trim();

    public void SetContent(string content) =>
        Content = string.IsNullOrWhiteSpace(content)
            ? throw new ArgumentException("Content cannot be empty or whitespace.", nameof(content))
            : content.Trim();

    public void SetSummary(string summary) =>
        Summary = string.IsNullOrWhiteSpace(summary)
            ? throw new ArgumentException("Summary cannot be empty or whitespace.", nameof(summary))
            : summary.Trim();

    public void SetSlug(string slug) =>
        Slug = string.IsNullOrWhiteSpace(slug)
            ? throw new ArgumentException("Slug cannot be empty or whitespace.", nameof(slug))
            : slug.Trim();

    public void SetAuthor(string authorId) =>
        AuthorId = string.IsNullOrWhiteSpace(authorId)
            ? throw new ArgumentException("AuthorId cannot be empty or whitespace.", nameof(authorId))
            : authorId.Trim();

    public void SetCategory(int categoryId)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(categoryId, 0);
        CategoryId = categoryId;
    }

    public void SetImageUrl(string? imageUrl) =>
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();

    public void SetFeatured(bool isFeatured) => IsFeatured = isFeatured;

    /// <summary>
    /// Goruntulenme sayaci yalnizca artabilir; disaridan rastgele bir degere
    /// set edilemez. Sayac artisi bir "guncelleme" sayilmaz, bu yuzden
    /// UpdatedAt'e dokunulmaz.
    /// </summary>
    public void IncrementViewCount() => ViewCount++;

    public void AddComment(Comment comment)
    {
        ArgumentNullException.ThrowIfNull(comment);
        _comments.Add(comment);
    }
}
