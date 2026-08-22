using Blog.Application.Abstractions.Identity;
using Blog.Application.DTOs;
using Blog.WebUI.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Blog.WebUI.Controllers;

/// <summary>
/// Bu controller artik UserManager, ApplicationUser veya JWT imzalama
/// anahtarini tanimiyor; hepsi IIdentityService'in arkasinda.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
// Her iki uc da hiz sinirli. Login'de korunan sey parolalardir: sinirsiz
// deneme hakki, zayif bir parolayi er ya da gec bulunabilir kilar. Register'da
// korunan sey veritabanidir: bir betik dakikada binlerce hesap acamamalidir.
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class AuthController : ControllerBase
{
    private readonly IIdentityService _identityService;

    public AuthController(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _identityService.LoginAsync(request, cancellationToken);
        return response.Success ? Ok(response) : Unauthorized(response);
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _identityService.RegisterAsync(request, cancellationToken);
        return response.Success ? Created(string.Empty, response) : BadRequest(response);
    }
}
