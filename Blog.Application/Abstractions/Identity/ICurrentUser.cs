namespace Blog.Application.Abstractions.Identity;

/// <summary>
/// "Bu istegi kim yapiyor?" sorusunun Application tarafindaki cevabi.
/// Uygulama servisleri, sahiplik kontrolu icin HttpContext'e veya
/// ClaimsPrincipal'a bagimli olmadan bu arayuzu kullanir. Implementasyon
/// sunum katmanindadir (Blog.WebUI/Identity/CurrentUser.cs), cunku
/// "istek" kavraminin sahibi orasidir.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Kimlik dogrulanmamissa null.</summary>
    string? UserId { get; }

    bool IsAuthenticated { get; }

    bool IsInRole(string role);
}
