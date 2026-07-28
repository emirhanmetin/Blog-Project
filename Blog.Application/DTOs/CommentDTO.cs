namespace Blog.Application.DTOs
{
    public class CommentDTO
    {
        public int Id { get; set; }
        public string Content { get; set; } = null!;
        public string AuthorId { get; set; } = null!;
        public int PostId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
    public class CreateCommentDTO
    {
        public string Content { get; set; } = null!;
        public int PostId { get; set; }
    }
    public class UpdateCommentDTO
    {
        public string Content { get; set; } = null!;
    }
}