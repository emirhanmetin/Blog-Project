using Blog.Application.Abstractions.Identity;
using System.Security.Claims;

namespace Blog.WebUI.Identity;

/// <summary>
/// ICurrentUser'in HTTP tarafindaki karsiligi. Bu sinifin sunum katmaninda
/// olmasi bilinclidir: "istek" ve "claim" kavramlarinin sahibi burasidir.
/// Application katmani yalnizca arayuzu gorur, dolayisiyla servisler bir
/// HttpContext olmadan da test edilebilir.
/// </summary>
internal sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public string? UserId => Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;
}
