using Blog.Application.Abstractions.Services;
using Blog.Application.DTOs;
using Blog.WebUI.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Blog.WebUI.Controllers;

/// <summary>
/// Sohbet botu uclari. Kimlik dogrulama istemez: bot yalnizca herkese acik
/// icerigi okur ve hicbir yan etkili islem yapmaz.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Arayuzde cip olarak gosterilecek hazir sorular.
    /// </summary>
    /// <remarks>
    /// Katalog sunucudan okunur; yeni bir hazir soru eklemek icin arayuz
    /// koduna dokunmak gerekmez.
    /// </remarks>
    [HttpGet("presets")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ChatPresetDTO>> GetPresets() =>
        Ok(_chatService.GetPresets());

    /// <summary>Bota soru sorar.</summary>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Chat)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ChatResponseDTO>> Ask(
        [FromBody] ChatRequestDTO request,
        CancellationToken cancellationToken) =>
        Ok(await _chatService.AskAsync(request, cancellationToken));
}
