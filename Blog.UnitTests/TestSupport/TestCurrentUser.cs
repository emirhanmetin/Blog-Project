using Blog.Application.Abstractions.Identity;
using Blog.Application.Common.Identity;

namespace Blog.UnitTests.TestSupport;

/// <summary>
/// <see cref="ICurrentUser"/>'in test karsiligi. Mock cercevesi yerine elle
/// yazildi: yetkilendirme testlerinin okunurlugu "kim istekte bulunuyor"
/// sorusunun cevabinin tek bakista gorulmesine bagli.
/// </summary>
internal sealed class TestCurrentUser : ICurrentUser
{
    private readonly HashSet<string> _roles;

    private TestCurrentUser(string? userId, params string[] roles)
    {
        UserId = userId;
        _roles = new HashSet<string>(roles, StringComparer.Ordinal);
    }

    public string? UserId { get; }

    public bool IsAuthenticated => !string.IsNullOrEmpty(UserId);

    public bool IsInRole(string role) => _roles.Contains(role);

    /// <summary>Giris yapmamis ziyaretci.</summary>
    public static TestCurrentUser Anonymous() => new(null);

    /// <summary>Giris yapmis siradan uye.</summary>
    public static TestCurrentUser Member(string userId) => new(userId, Roles.Member);

    /// <summary>Her seye yetkili yonetici.</summary>
    public static TestCurrentUser Admin(string userId) => new(userId, Roles.Admin);
}
