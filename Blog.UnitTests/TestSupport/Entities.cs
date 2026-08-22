using System.Reflection;
using Blog.Domain.Common;
using Blog.Domain.Entities;

namespace Blog.UnitTests.TestSupport;

/// <summary>
/// Test verisi uretir.
/// </summary>
/// <remarks>
/// <see cref="BaseEntity.Id"/> disaridan atanamaz (<c>protected set</c>) —
/// bu, uretim kodunda dogru bir karardir: kimligi veritabani verir. Testlerin
/// yine de kimlik atayabilmesi icin burada yansima kullaniliyor. Bunun tek
/// alternatifi entity'yi test ugruna gevsetmekti; kapsullemeyi bozmak yerine
/// cirkinligi test tarafinda tutmak tercih edildi.
/// </remarks>
internal static class Entities
{
    private static readonly PropertyInfo IdProperty =
        typeof(BaseEntity).GetProperty(nameof(BaseEntity.Id))
        ?? throw new InvalidOperationException("BaseEntity.Id bulunamadi.");

    private static T WithId<T>(T entity, int id) where T : BaseEntity
    {
        IdProperty.SetValue(entity, id);
        return entity;
    }

    public static Post Post(
        int id = 1,
        string authorId = "yazar-1",
        int categoryId = 1,
        string title = "Test Yazisi") =>
        WithId(
            new Post(
                title: title,
                content: "Bu yazinin icerigi en az yirmi karakter uzunlugundadir.",
                summary: "Kisa bir ozet metni.",
                slug: "test-yazisi",
                authorId: authorId,
                categoryId: categoryId),
            id);

    public static Comment Comment(
        int id = 1,
        string authorId = "yorumcu-1",
        int postId = 1) =>
        WithId(new Comment("Bu bir test yorumudur.", postId, authorId), id);

    public static Category Category(int id = 1, string name = "Teknoloji") =>
        WithId(new Category(name, "Teknoloji yazilari.", "teknoloji"), id);
}
