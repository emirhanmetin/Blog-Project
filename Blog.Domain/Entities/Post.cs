using Blog.Domain.Common;
namespace Blog.Domain.Entities;

public class Post : BaseEntity
{
    public string Title { get; private set; }
    public string Content { get; private set; }
    public string Slug { get; private set; }
    public string AuthorId { get; private set; }
    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    private readonly List<Comment> _comments = new();
    public IReadOnlyCollection<Comment> Comments => _comments.AsReadOnly();
    private Post() { }
    public Post(string title, string content, string slug, string authorId, int categoryId)
    {
        SetTitle(title);
        SetContent(content);
        SetSlug(slug);
        CategoryId = categoryId;
        AuthorId = authorId;
    }
    public void SetTitle(string title) =>
        Title = string.IsNullOrWhiteSpace(title)
        ? throw new ArgumentException("Title cannot be empty or whitespace.", nameof(title)) : title.Trim();

    public void SetContent(string content) =>
        Content = string.IsNullOrWhiteSpace(content)
        ? throw new ArgumentException("Content cannot be empty or whitespace.", nameof(content)) : content.Trim();
    public void SetSlug(string slug) =>
        Slug = string.IsNullOrWhiteSpace(slug)
        ? throw new ArgumentException("Slug cannot be empty or whitespace.", nameof(slug)) : slug.Trim();
    public void AddComment(Comment comment)
    {
        ArgumentNullException.ThrowIfNull(comment);
        _comments.Add(comment);
    }
}