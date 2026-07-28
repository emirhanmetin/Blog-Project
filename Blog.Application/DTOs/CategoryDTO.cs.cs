namespace Blog.Application.DTOs
{
    public class CategoryDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int PostCount { get; set; }
    }
    public class CreateCategoryDTO
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
    }
    public class UpdateCategoryDTO
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
    }
}