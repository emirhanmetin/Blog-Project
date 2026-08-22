using Blog.Domain.Common;

namespace Blog.Domain.Entities;

public class Category : BaseEntity
{
    private readonly List<Post> _posts = new();

    private Category() { }

    public Category(string name, string description, string slug, string? icon = null)
    {
        SetName(name);
        SetDescription(description);
        SetSlug(slug);
        SetIcon(icon);
    }

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;

    /// <summary>Arayuzde kategori yaninda gosterilen ikon anahtari (ornek: "code", "database").</summary>
    public string? Icon { get; private set; }

    public IReadOnlyCollection<Post> Posts => _posts.AsReadOnly();

    public void SetName(string name) =>
        Name = string.IsNullOrWhiteSpace(name)
            ? throw new ArgumentException("Name cannot be empty or whitespace.", nameof(name))
            : name.Trim();

    public void SetDescription(string description) =>
        Description = string.IsNullOrWhiteSpace(description)
            ? throw new ArgumentException("Description cannot be empty or whitespace.", nameof(description))
            : description.Trim();

    public void SetSlug(string slug) =>
        Slug = string.IsNullOrWhiteSpace(slug)
            ? throw new ArgumentException("Slug cannot be empty or whitespace.", nameof(slug))
            : slug.Trim();

    public void SetIcon(string? icon) =>
        Icon = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim();
}
