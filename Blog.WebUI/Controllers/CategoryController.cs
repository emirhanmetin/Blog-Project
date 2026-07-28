using Blog.Application.DTOs;
using Blog.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.WebUI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        private readonly ILogger<CategoryController> _logger;

        public CategoryController(ICategoryService categoryService, ILogger<CategoryController> logger)
        {
            _categoryService = categoryService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CategoryDTO>>> GetAll(CancellationToken cancellationToken)
        {
            try
            {
                var categories = await _categoryService.GetAllAsync(cancellationToken);
                var categoryDtos = new List<CategoryDTO>();

                foreach (var category in categories)
                {
                    var postCount = await _categoryService.GetPostCountAsync(category.Id, cancellationToken);
                    categoryDtos.Add(MapToDto(category, postCount));
                }

                return Ok(categoryDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all categories");
                return StatusCode(500, new { message = "An error occurred while fetching categories" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CategoryDTO>> GetById(int id, CancellationToken cancellationToken)
        {
            try
            {
                var category = await _categoryService.GetByIdAsync(id, cancellationToken);
                if (category is null)
                    return NotFound(new { message = "Category not found" });

                var postCount = await _categoryService.GetPostCountAsync(id, cancellationToken);
                return Ok(MapToDto(category, postCount));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting category by id");
                return StatusCode(500, new { message = "An error occurred while fetching the category" });
            }
        }

        [HttpGet("ordered/name")]
        public async Task<ActionResult<IEnumerable<CategoryDTO>>> GetAllOrderedByName(
            CancellationToken cancellationToken)
        {
            try
            {
                var categories = await _categoryService.GetAllOrderedByNameAsync(cancellationToken);
                var categoryDtos = new List<CategoryDTO>();

                foreach (var category in categories)
                {
                    var postCount = await _categoryService.GetPostCountAsync(category.Id, cancellationToken);
                    categoryDtos.Add(MapToDto(category, postCount));
                }

                return Ok(categoryDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting categories ordered by name");
                return StatusCode(500, new { message = "An error occurred while fetching categories" });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<int>> Create(
            [FromBody] CreateCategoryDTO dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var categoryId = await _categoryService.CreateAsync(
                    dto.Name,
                    dto.Description,
                    cancellationToken);

                return CreatedAtAction(nameof(GetById), new { id = categoryId }, new { id = categoryId });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating category");
                return StatusCode(500, new { message = "An error occurred while creating the category" });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdateCategoryDTO dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await _categoryService.UpdateAsync(
                    id,
                    dto.Name,
                    dto.Description,
                    cancellationToken);

                if (!result)
                    return NotFound(new { message = "Category not found" });

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating category");
                return StatusCode(500, new { message = "An error occurred while updating the category" });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _categoryService.DeleteAsync(id, cancellationToken);
                if (!result)
                    return NotFound(new { message = "Category not found" });

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting category");
                return StatusCode(500, new { message = "An error occurred while deleting the category" });
            }
        }

        private CategoryDTO MapToDto(Blog.Domain.Entities.Category category, int postCount)
        {
            return new CategoryDTO
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt,
                PostCount = postCount
            };
        }
    }
}