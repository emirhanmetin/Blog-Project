using System.ComponentModel.DataAnnotations;

namespace Blog.Application.DTOs;

public class PostDTO
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Summary { get; set; } = null!;

    /// <summary>Liste uclarinda bos birakilir; yalnizca tek yazi uclarinda doldurulur.</summary>
    public string? Content { get; set; }

    public string Slug { get; set; } = null!;
    public string AuthorId { get; set; } = null!;
    public string AuthorName { get; set; } = null!;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;
    public string CategorySlug { get; set; } = null!;
    public string? ImageUrl { get; set; }
    public int ViewCount { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int CommentCount { get; set; }

    /// <summary>Isteyen kullanicinin bu yaziyi duzenleyip silebilecegini belirtir.</summary>
    public bool CanEdit { get; set; }
}

public class CreatePostDTO
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Başlık 3-200 karakter olmalıdır.")]
    public string Title { get; set; } = null!;

    [Required(ErrorMessage = "İçerik zorunludur.")]
    [MinLength(20, ErrorMessage = "İçerik en az 20 karakter olmalıdır.")]
    public string Content { get; set; } = null!;

    [Required(ErrorMessage = "Özet zorunludur.")]
    [StringLength(400, MinimumLength = 10, ErrorMessage = "Özet 10-400 karakter olmalıdır.")]
    public string Summary { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir kategori seçin.")]
    public int CategoryId { get; set; }

    [StringLength(500)]
    [Url(ErrorMessage = "Görsel adresi geçerli bir URL olmalıdır.")]
    public string? ImageUrl { get; set; }

    // Slug bilincli olarak yok: sunucu basliktan uretir.
}

public class UpdatePostDTO
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Başlık 3-200 karakter olmalıdır.")]
    public string Title { get; set; } = null!;

    [Required(ErrorMessage = "İçerik zorunludur.")]
    [MinLength(20, ErrorMessage = "İçerik en az 20 karakter olmalıdır.")]
    public string Content { get; set; } = null!;

    [Required(ErrorMessage = "Özet zorunludur.")]
    [StringLength(400, MinimumLength = 10, ErrorMessage = "Özet 10-400 karakter olmalıdır.")]
    public string Summary { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir kategori seçin.")]
    public int CategoryId { get; set; }

    [StringLength(500)]
    [Url(ErrorMessage = "Görsel adresi geçerli bir URL olmalıdır.")]
    public string? ImageUrl { get; set; }
}
