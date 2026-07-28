using Blog.Application.DTOs;
using Blog.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Blog.WebUI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CommentController : ControllerBase
    {
        private readonly ICommentService _commentService;
        private readonly ILogger<CommentController> _logger;

        public CommentController(ICommentService commentService, ILogger<CommentController> logger)
        {
            _commentService = commentService;
            _logger = logger;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CommentDTO>> GetById(int id, CancellationToken cancellationToken)
        {
            try
            {
                var comment = await _commentService.GetByIdAsync(id, cancellationToken);
                if (comment is null)
                    return NotFound(new { message = "Comment not found" });

                return Ok(MapToDto(comment));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting comment by id");
                return StatusCode(500, new { message = "An error occurred while fetching the comment" });
            }
        }

        [HttpGet("post/{postId}")]
        public async Task<ActionResult<IEnumerable<CommentDTO>>> GetByPostId(
            int postId,
            CancellationToken cancellationToken)
        {
            try
            {
                var comments = await _commentService.GetByPostIdAsync(postId, cancellationToken);
                var commentDtos = comments.Select(c => MapToDto(c)).ToList();
                return Ok(commentDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting comments by post id");
                return StatusCode(500, new { message = "An error occurred while fetching comments" });
            }
        }

        [HttpGet("author/{authorId}")]
        public async Task<ActionResult<IEnumerable<CommentDTO>>> GetByAuthorId(
            string authorId,
            CancellationToken cancellationToken)
        {
            try
            {
                var comments = await _commentService.GetByAuthorIdAsync(authorId, cancellationToken);
                var commentDtos = comments.Select(c => MapToDto(c)).ToList();
                return Ok(commentDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting comments by author id");
                return StatusCode(500, new { message = "An error occurred while fetching comments" });
            }
        }

        [HttpGet("latest/{count}")]
        public async Task<ActionResult<IEnumerable<CommentDTO>>> GetLatest(
            int count,
            CancellationToken cancellationToken)
        {
            try
            {
                var comments = await _commentService.GetLatestCommentsAsync(count, cancellationToken);
                var commentDtos = comments.Select(c => MapToDto(c)).ToList();
                return Ok(commentDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting latest comments");
                return StatusCode(500, new { message = "An error occurred while fetching latest comments" });
            }
        }

        [Authorize]
        [HttpPost]
        public async Task<ActionResult<int>> Create(
            [FromBody] CreateCommentDTO dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var authorId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(authorId))
                    return Unauthorized(new { message = "User not authenticated" });

                var commentId = await _commentService.CreateAsync(
                    dto.Content,
                    dto.PostId,
                    authorId,
                    cancellationToken);

                return CreatedAtAction(nameof(GetById), new { id = commentId }, new { id = commentId });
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
                _logger.LogError(ex, "Error creating comment");
                return StatusCode(500, new { message = "An error occurred while creating the comment" });
            }
        }

        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdateCommentDTO dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await _commentService.UpdateAsync(id, dto.Content, cancellationToken);
                if (!result)
                    return NotFound(new { message = "Comment not found" });

                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating comment");
                return StatusCode(500, new { message = "An error occurred while updating the comment" });
            }
        }

        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _commentService.DeleteAsync(id, cancellationToken);
                if (!result)
                    return NotFound(new { message = "Comment not found" });

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting comment");
                return StatusCode(500, new { message = "An error occurred while deleting the comment" });
            }
        }

        private CommentDTO MapToDto(Blog.Domain.Entities.Comment comment)
        {
            return new CommentDTO
            {
                Id = comment.Id,
                Content = comment.Content,
                AuthorId = comment.AuthorId,
                PostId = comment.PostId,
                CreatedAt = comment.CreatedAt,
                UpdatedAt = comment.UpdatedAt
            };
        }
    }
}