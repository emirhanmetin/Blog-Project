using Blog.Application.DTOs;
using Blog.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Blog.WebUI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PostController : ControllerBase
    {
        private readonly IPostService _postService;
        private readonly ILogger<PostController> _logger;

        public PostController(IPostService postService, ILogger<PostController> logger)
        {
            _postService = postService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<PostDTO>>> GetAll(CancellationToken cancellationToken)
        {
            try
            {
                var posts = await _postService.GetAllAsync(cancellationToken);
                var postDtos = posts.Select(p => MapToDto(p)).ToList();
                return Ok(postDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all posts");
                return StatusCode(500, new { message = "An error occurred while fetching posts" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<PostDTO>> GetById(int id, CancellationToken cancellationToken)
        {
            try
            {
                var post = await _postService.GetByIdAsync(id, cancellationToken);
                if (post is null)
                    return NotFound(new { message = "Post not found" });

                return Ok(MapToDto(post));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting post by id");
                return StatusCode(500, new { message = "An error occurred while fetching the post" });
            }
        }

        [HttpGet("slug/{slug}")]
        public async Task<ActionResult<PostDTO>> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            try
            {
                var post = await _postService.GetBySlugAsync(slug, cancellationToken);
                if (post is null)
                    return NotFound(new { message = "Post not found" });

                return Ok(MapToDto(post));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting post by slug");
                return StatusCode(500, new { message = "An error occurred while fetching the post" });
            }
        }

        [HttpGet("latest/{count}")]
        public async Task<ActionResult<IEnumerable<PostDTO>>> GetLatest(int count, CancellationToken cancellationToken)
        {
            try
            {
                var posts = await _postService.GetLatestPostsAsync(count, cancellationToken);
                var postDtos = posts.Select(p => MapToDto(p)).ToList();
                return Ok(postDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting latest posts");
                return StatusCode(500, new { message = "An error occurred while fetching latest posts" });
            }
        }

        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<PostDTO>>> GetByCategory(int categoryId, CancellationToken cancellationToken)
        {
            try
            {
                var posts = await _postService.GetPostsByCategoryAsync(categoryId, cancellationToken);
                var postDtos = posts.Select(p => MapToDto(p)).ToList();
                return Ok(postDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting posts by category");
                return StatusCode(500, new { message = "An error occurred while fetching posts" });
            }
        }

        [Authorize]
        [HttpPost]
        public async Task<ActionResult<int>> Create(
            [FromBody] CreatePostDTO dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var authorId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(authorId))
                    return Unauthorized(new { message = "User not authenticated" });

                var postId = await _postService.CreateAsync(
                    dto.Title,
                    dto.Content,
                    dto.Slug,
                    authorId,
                    dto.CategoryId,
                    cancellationToken);

                return CreatedAtAction(nameof(GetById), new { id = postId }, new { id = postId });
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
                _logger.LogError(ex, "Error creating post");
                return StatusCode(500, new { message = "An error occurred while creating the post" });
            }
        }

        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdatePostDTO dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await _postService.UpdateAsync(
                    id,
                    dto.Title,
                    dto.Content,
                    dto.Slug,
                    dto.CategoryId,
                    cancellationToken);

                if (!result)
                    return NotFound(new { message = "Post not found" });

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
                _logger.LogError(ex, "Error updating post");
                return StatusCode(500, new { message = "An error occurred while updating the post" });
            }
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _postService.DeleteAsync(id, cancellationToken);
                if (!result)
                    return NotFound(new { message = "Post not found" });

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting post");
                return StatusCode(500, new { message = "An error occurred while deleting the post" });
            }
        }

        private PostDTO MapToDto(Blog.Domain.Entities.Post post)
        {
            return new PostDTO
            {
                Id = post.Id,
                Title = post.Title,
                Content = post.Content,
                Slug = post.Slug,
                AuthorId = post.AuthorId,
                CategoryId = post.CategoryId,
                CategoryName = post.Category?.Name ?? "Unknown",
                CreatedAt = post.CreatedAt,
                UpdatedAt = post.UpdatedAt,
                CommentCount = post.Comments.Count
            };
        }
    }
}