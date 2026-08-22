using System.ComponentModel.DataAnnotations;

namespace Blog.Application.DTOs;

public class CategoryDTO
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Icon { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int PostCount { get; set; }
}

public class CreateCategoryDTO
{
    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Kategori adı 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Açıklama 5-500 karakter olmalıdır.")]
    public string Description { get; set; } = null!;

    [StringLength(40)]
    public string? Icon { get; set; }
}

public class UpdateCategoryDTO
{
    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Kategori adı 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Açıklama 5-500 karakter olmalıdır.")]
    public string Description { get; set; } = null!;

    [StringLength(40)]
    public string? Icon { get; set; }
}
