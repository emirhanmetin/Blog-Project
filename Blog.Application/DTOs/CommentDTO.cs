using System.ComponentModel.DataAnnotations;

namespace Blog.Application.DTOs;

public class CommentDTO
{
    public int Id { get; set; }
    public string Content { get; set; } = null!;
    public string AuthorId { get; set; } = null!;
    public string AuthorName { get; set; } = null!;
    public int PostId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Isteyen kullanicinin bu yorumu duzenleyip silebilecegini belirtir.</summary>
    public bool CanEdit { get; set; }
}

public class CreateCommentDTO
{
    [Required(ErrorMessage = "Yorum içeriği zorunludur.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Yorum 2-1000 karakter olmalıdır.")]
    public string Content { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir yazı seçin.")]
    public int PostId { get; set; }
}

public class UpdateCommentDTO
{
    [Required(ErrorMessage = "Yorum içeriği zorunludur.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Yorum 2-1000 karakter olmalıdır.")]
    public string Content { get; set; } = null!;
}
