using Blog.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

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
        public int PostId { get; set; }
        public string AuthorId { get; set; }
        public string Content { get; private set; } = string.Empty;
        public void setContent(string content) =>
            Content = string.IsNullOrWhiteSpace(content)
            ? throw new ArgumentException("Content cannot be empty or whitespace.", nameof(content)) : content.Trim();
    }
}
