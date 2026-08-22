namespace Blog.Application.Common.Identity;

/// <summary>
/// Rol adlari. Infrastructure'dan Application'a tasindi: bir rolun var
/// olmasi bir yetkilendirme kararidir, ASP.NET Core Identity ayrintisi
/// degil. Boylece hem sunum katmanindaki [Authorize(Roles = ...)]
/// nitelikleri hem de seeder ayni sabitleri kullanabilir; rol adi bir
/// yerde degisirse derleme kirilir, sessizce yanlis calismaz.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Author = "Author";
    public const string Member = "Member";

    public static IReadOnlyList<string> All { get; } = [Admin, Author, Member];
}
