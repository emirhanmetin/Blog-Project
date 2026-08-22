using Blog.Domain.Common;

namespace Blog.Domain.Entities;

public class Comment : BaseEntity
{
    private Comment() { }

    public Comment(string content, int postId, string authorId)
    {
        SetContent(content);
        SetPost(postId);
        SetAuthor(authorId);
    }

    public string Content { get; private set; } = string.Empty;
    public int PostId { get; private set; }
    public string AuthorId { get; private set; } = string.Empty;
    public Post Post { get; private set; } = null!;

    public void SetContent(string content) =>
        Content = string.IsNullOrWhiteSpace(content)
            ? throw new ArgumentException("Content cannot be empty or whitespace.", nameof(content))
            : content.Trim();

    public void SetAuthor(string authorId) =>
        AuthorId = string.IsNullOrWhiteSpace(authorId)
            ? throw new ArgumentException("AuthorId cannot be empty or whitespace.", nameof(authorId))
            : authorId.Trim();

    public void SetPost(int postId)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(postId, 0);
        PostId = postId;
    }
}
