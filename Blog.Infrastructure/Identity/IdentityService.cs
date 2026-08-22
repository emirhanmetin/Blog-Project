using Blog.Application.Abstractions.Identity;
using Blog.Application.Common.Identity;
using Blog.Application.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Blog.Infrastructure.Identity;

/// <summary>
/// IIdentityService'in ASP.NET Core Identity ile karsilanmasi.
/// UserManager, ApplicationUser ve JWT uretimi bu sinifin icinde kalir;
/// AuthController bunlarin hicbirini tanimaz.
/// </summary>
internal sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenGenerator _tokenGenerator;
    private readonly ILogger<IdentityService> _logger;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        JwtTokenGenerator tokenGenerator,
        ILogger<IdentityService> logger)
    {
        _userManager = userManager;
        _tokenGenerator = tokenGenerator;
        _logger = logger;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _userManager.FindByEmailAsync(request.Email);

        // Kullanici yoksa da sifre yanlissa da ayni mesaj donuyor:
        // farkli mesaj vermek, hangi e-postalarin kayitli oldugunu sizdirir.
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return new LoginResponse { Success = false, Message = "Invalid email or password" };
        }

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAtUtc) = _tokenGenerator.Generate(user, roles);

        _logger.LogInformation("User {UserId} logged in successfully", user.Id);

        return new LoginResponse
        {
            Success = true,
            Message = "Login successful",
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email!,
                UserName = user.UserName
            }
        };
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Password != request.ConfirmPassword)
            return new RegisterResponse { Success = false, Message = "Passwords do not match" };

        var user = new ApplicationUser(request.FirstName, request.LastName, request.Email);

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return new RegisterResponse
            {
                Success = false,
                Message = string.Join(", ", result.Errors.Select(error => error.Description))
            };
        }

        await _userManager.AddToRoleAsync(user, Roles.Member);

        _logger.LogInformation("User {UserId} registered successfully", user.Id);

        return new RegisterResponse
        {
            Success = true,
            Message = "Registration successful. Please login."
        };
    }
}
