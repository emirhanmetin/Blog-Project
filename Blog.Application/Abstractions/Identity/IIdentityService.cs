using Blog.Application.DTOs;

namespace Blog.Application.Abstractions.Identity;

/// <summary>
/// Kimlik dogrulama islemlerinin Application tarafindaki sozlesmesi.
/// ASP.NET Core Identity, UserManager ve JWT uretimi gibi ayrintilar
/// bilincli olarak bu arayuzun arkasinda kalir; sunum katmani
/// Infrastructure tiplerini hic gormez.
/// </summary>
public interface IIdentityService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
}
