using Blog.Application.Abstractions.Services;
using Blog.Application.DTOs;
using Blog.WebUI.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace Blog.WebUI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class PostController : ControllerBase
{
    private readonly IPostService _postService;
    private readonly IOutputCacheStore _outputCache;

    public PostController(IPostService postService, IOutputCacheStore outputCache)
    {
        _postService = postService;
        _outputCache = outputCache;
    }

    /// <summary>
    /// Yazi listelerinin onbellegini temizler. Veriyi degistiren her islemden
    /// sonra cagrilir; aksi halde yazar kendi yazisini olusturduktan sonra
    /// otuz saniye boyunca listede goremezdi.
    /// </summary>
    private Task InvalidatePostCachesAsync(CancellationToken cancellationToken) =>
        _outputCache.EvictByTagAsync(OutputCachePolicies.PostsTag, cancellationToken).AsTask();

    /// <summary>Sayfalanmis yazi listesi. Kategoriye ve arama metnine gore filtrelenebilir.</summary>
    [HttpGet]
    [OutputCache(PolicyName = OutputCachePolicies.PublicLists)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<PostDTO>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 9,
        [FromQuery] int? categoryId = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var request = new PageRequest { Page = page, PageSize = pageSize };
        return Ok(await _postService.GetPagedAsync(request, categoryId, search, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostDTO>> GetById(int id, CancellationToken cancellationToken)
    {
        var post = await _postService.GetByIdAsync(id, cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    /// <summary>Yazi detayi. Bu uc goruntulenme sayacini artirir.</summary>
    [HttpGet("slug/{slug}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostDTO>> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var post = await _postService.GetBySlugAsync(slug, cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpGet("featured")]
    [OutputCache(PolicyName = OutputCachePolicies.PublicLists)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostDTO>> GetFeatured(CancellationToken cancellationToken)
    {
        var post = await _postService.GetFeaturedPostAsync(cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpGet("latest/{count:int}")]
    [OutputCache(PolicyName = OutputCachePolicies.PublicLists)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PostDTO>>> GetLatest(int count, CancellationToken cancellationToken)
    {
        return Ok(await _postService.GetLatestPostsAsync(count, cancellationToken));
    }

    [HttpGet("popular/{count:int}")]
    [OutputCache(PolicyName = OutputCachePolicies.PublicLists)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PostDTO>>> GetPopular(int count, CancellationToken cancellationToken)
    {
        return Ok(await _postService.GetPopularPostsAsync(count, cancellationToken));
    }

    [HttpGet("category/{categoryId:int}")]
    [OutputCache(PolicyName = OutputCachePolicies.PublicLists)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PostDTO>>> GetByCategory(int categoryId, CancellationToken cancellationToken)
    {
        return Ok(await _postService.GetPostsByCategoryAsync(categoryId, cancellationToken));
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Create(
        [FromBody] CreatePostDTO request,
        CancellationToken cancellationToken)
    {
        // Yazar kimligi burada okunmuyor: PostService onu ICurrentUser'dan
        // alir, boylece istek govdesiyle baska bir yazar adina yazi
        // olusturmak mumkun degildir.
        var postId = await _postService.CreateAsync(request, cancellationToken);
        await InvalidatePostCachesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = postId }, new { id = postId });
    }

    /// <summary>Yalnizca yazinin sahibi veya Admin guncelleyebilir; aksi halde 403.</summary>
    [Authorize]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdatePostDTO request,
        CancellationToken cancellationToken)
    {
        await _postService.UpdateAsync(id, request, cancellationToken);
        await InvalidatePostCachesAsync(cancellationToken);

        return NoContent();
    }

    /// <summary>Yalnizca yazinin sahibi veya Admin silebilir; aksi halde 403.</summary>
    [Authorize]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _postService.DeleteAsync(id, cancellationToken);
        await InvalidatePostCachesAsync(cancellationToken);

        return NoContent();
    }
}
