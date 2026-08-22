using Blog.Application.Abstractions.Identity;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Blog.Infrastructure.Identity;

/// <summary>
/// Kullanici adlarini tek sorguda cozer. UserManager.FindByIdAsync'i
/// dongude cagirmak yazar sayisi kadar sorgu uretirdi.
/// </summary>
internal sealed class UserLookupService : IUserLookupService
{
    private readonly BlogDbContext _context;

    public UserLookupService(BlogDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
            return new Dictionary<string, string>();

        var users = await _context.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.FirstName,
                user.LastName,
                user.UserName,
                user.Email
            })
            .ToListAsync(cancellationToken);

        return users.ToDictionary(
            user => user.Id,
            user =>
            {
                var fullName = $"{user.FirstName} {user.LastName}".Trim();
                // Ad soyad bos kalmissa kullanici adina, o da yoksa
                // e-postanin yerel kismina dusulur.
                return string.IsNullOrWhiteSpace(fullName)
                    ? user.UserName ?? user.Email?.Split('@')[0] ?? "Kullanıcı"
                    : fullName;
            });
    }
}
