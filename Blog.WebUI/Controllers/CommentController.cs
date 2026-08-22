using Blog.Application.Abstractions.Services;
using Blog.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.WebUI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CommentController : ControllerBase
{
    private readonly ICommentService _commentService;

    public CommentController(ICommentService commentService)
    {
        _commentService = commentService;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentDTO>> GetById(int id, CancellationToken cancellationToken)
    {
        var comment = await _commentService.GetByIdAsync(id, cancellationToken);
        return comment is null ? NotFound() : Ok(comment);
    }

    [HttpGet("post/{postId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CommentDTO>>> GetByPostId(int postId, CancellationToken cancellationToken)
    {
        return Ok(await _commentService.GetByPostIdAsync(postId, cancellationToken));
    }

    [HttpGet("author/{authorId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CommentDTO>>> GetByAuthorId(string authorId, CancellationToken cancellationToken)
    {
        return Ok(await _commentService.GetByAuthorIdAsync(authorId, cancellationToken));
    }

    [HttpGet("latest/{count:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CommentDTO>>> GetLatest(int count, CancellationToken cancellationToken)
    {
        return Ok(await _commentService.GetLatestCommentsAsync(count, cancellationToken));
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Create(
        [FromBody] CreateCommentDTO request,
        CancellationToken cancellationToken)
    {
        var commentId = await _commentService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = commentId }, new { id = commentId });
    }

    [Authorize]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCommentDTO request,
        CancellationToken cancellationToken)
    {
        await _commentService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _commentService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
