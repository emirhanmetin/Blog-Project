using Blog.Domain.Common;

namespace Blog.Domain.Entities
{
    public class Comment : BaseEntity
    {
        private Comment()
        {
        }
        public Comment(string content, int postId, string authorId)
        {
            setContent(content);
            PostId = postId;
            AuthorId = authorId;

        }
        public Post Post { get; set; } 
        public int PostId { get; set; }
        public string AuthorId { get; set; }=string.Empty;
        public string Content { get; private set; } = string.Empty;
        public void setContent(string content) =>
            Content = string.IsNullOrWhiteSpace(content)
            ? throw new ArgumentException("Content cannot be empty or whitespace.", nameof(content)) : content.Trim();
    }
}
