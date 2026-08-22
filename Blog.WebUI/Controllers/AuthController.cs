using Blog.Application.Abstractions.Identity;
using Blog.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Blog.WebUI.Controllers;

/// <summary>
/// Bu controller artik UserManager, ApplicationUser veya JWT imzalama
/// anahtarini tanimiyor; hepsi IIdentityService'in arkasinda.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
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
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _identityService.RegisterAsync(request, cancellationToken);
        return response.Success ? Created(string.Empty, response) : BadRequest(response);
    }
}
