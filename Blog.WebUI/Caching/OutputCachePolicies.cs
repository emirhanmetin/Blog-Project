using System.Security.Claims;
using Microsoft.AspNetCore.OutputCaching;

namespace Blog.WebUI.Caching;

/// <summary>
/// Cikti onbellegi politikalari.
/// </summary>
/// <remarks>
/// Onbellege alinan uclar ana sayfanin actigi uclardir: one cikan yazi, son
/// yazilar, populer yazilar. Bunlarin ortak ozelligi ayni cevabi cok sayida
/// ziyaretciye vermeleri ve verinin saniyesi saniyesine taze olmasinin
/// gerekmemesi — bir yazinin "populer" listesine otuz saniye gec girmesi
/// kimsenin fark edecegi bir sey degil.
///
/// DIKKAT EDILEN NOKTA: <c>PostDTO</c> kullaniciya OZEL bir alan tasir —
/// <c>CanEdit</c>. Bu cevabi tum kullanicilar arasinda paylasilan tek bir
/// kutuya koymak, bir kullanicinin "bu yaziyi duzenleyebilirsin" bilgisini
/// baskasina gostermek olurdu. Iki koruma birlikte kullaniliyor:
///
///   1. ASP.NET Core'un varsayilan cikti onbellegi kimligi dogrulanmis
///      istekleri zaten onbellege almaz.
///   2. Buna ek olarak cevap kullanici kimligine gore ayristiriliyor.
///      Ikincisi birincinin yedegi: varsayilan davranis bir gun degisirse
///      veya politika baska bir uca uygulanirsa sizinti olmasin.
///
/// Ikinci koruma tek basina da yeterdi; birlikte durmalari bilincli bir
/// "kemer ve askı" tercihidir, cunku buradaki hatanin bedeli yavas bir sayfa
/// degil yanlis kisiye gosterilen bir yetki.
/// </remarks>
public static class OutputCachePolicies
{
    /// <summary>Ana sayfanin actigi, ziyaretciye gore degismeyen listeler.</summary>
    public const string PublicLists = "public-lists";

    /// <summary>
    /// Yazi listelerini isaretleyen etiket. Bir yazi olusturuldugunda,
    /// guncellendiginde veya silindiginde bu etiketi tasiyan tum girdiler
    /// temizlenir — aksi halde yazar kendi yazisini olusturduktan sonra otuz
    /// saniye boyunca listede goremezdi. Sureli onbellek yeterli degildir;
    /// veriyi degistiren islem onbellegi de haberdar etmelidir.
    /// </summary>
    public const string PostsTag = "posts";

    private const int DefaultLifetimeSeconds = 30;

    /// <summary>
    /// Onbellek omru yapilandirmadan okunur ve 0 onbellegi kapatir.
    /// Bir sorun aninda onbellegi yeniden dagitmadan devre disi birakabilmek,
    /// "bayat veri mi goruyoruz" sorusunu dakikalar icinde cevaplamayi
    /// saglar. Ayni dugme, kazancin olculebilmesini de mumkun kilar.
    /// </summary>
    public static IServiceCollection AddApiOutputCache(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var lifetimeSeconds = configuration.GetValue(
            "Caching:PublicListsSeconds",
            DefaultLifetimeSeconds);

        return services.AddOutputCache(options =>
        {
            options.AddPolicy(PublicLists, policy => policy
                .Expire(TimeSpan.FromSeconds(Math.Max(lifetimeSeconds, 0)))
                .Tag(PostsTag)

                // Sayfalama ve filtre parametreleri farkli cevaplar uretir;
                // onbellek anahtari bunlari icermezse ikinci sayfayi isteyen
                // ziyaretciye birinci sayfa dondurulur.
                .SetVaryByQuery("page", "pageSize", "categoryId", "search")

                .VaryByValue(httpContext => new KeyValuePair<string, string>(
                    "user",
                    httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonim"))

                // 0 saniye = onbellek kapali.
                .With(_ => lifetimeSeconds > 0));
        });
    }
}
