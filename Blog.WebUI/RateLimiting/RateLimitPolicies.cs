using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Blog.WebUI.RateLimiting;

/// <summary>
/// Istek hizi sinirlari.
/// </summary>
/// <remarks>
/// Projedeki ilk hiz siniri sohbet ucu icin geldi, cunku tek bir istek
/// zincirin sonunda bir dil modeli cagrisina donusebilir ve bu ucu korumasiz
/// birakmak hem kotayi hem veritabanini acar.
///
/// Ikinci sinir kimlik dogrulama uclari icin eklendi ve gerekcesi farkli:
/// orada korunan sey kaynak degil PAROLA. Sinirsiz deneme hakki, zayif bir
/// parolayi er ya da gec bulunabilir kilar. ASP.NET Core Identity'nin kendi
/// lockout mekanizmasi hesap basina calisir; hiz siniri ise IP basina. Ikisi
/// farkli saldirilari karsilar: lockout tek hesaba yonelen denemeyi, hiz
/// siniri cok sayida hesabi tarayan betigi.
///
/// Degerler yapilandirmadan okunur. Sabit olsalardi testler gercekci bir
/// senaryoyu kurarken kendi sinirlarina takilirdi ve sinir, test kolayligi
/// ugruna gercekte olmasi gerekenden gevsek secilirdi.
/// </remarks>
public static class RateLimitPolicies
{
    public const string Chat = "chat";
    public const string Auth = "auth";

    private const string SectionName = "RateLimiting";

    public static IServiceCollection AddApiRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        var chat = Limit.From(section.GetSection("Chat"), permitLimit: 10, windowSeconds: 60);

        // Kimlik dogrulamada pencere daha uzun, hak daha az: normal bir insan
        // bes dakikada bes kez giris yapmaya calismaz, bir betik calisir.
        var auth = Limit.From(section.GetSection("Auth"), permitLimit: 5, windowSeconds: 300);

        return services.AddRateLimiter(options =>
        {
            options.AddPolicy(Chat, httpContext => FixedWindowPerIp(httpContext, chat));
            options.AddPolicy(Auth, httpContext => FixedWindowPerIp(httpContext, auth));

            // Varsayilan 503 yerine 429 ve istemcinin okuyabilecegi bir metin.
            // Arayuzdeki hata ayiklayici "detail" alanini kullaniciya gosterir.
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/problem+json";

                // Istemciye ne kadar bekleyecegi soylenir; RFC 9110'un 429 icin
                // onerdigi davranis budur.
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString();
                }

                await context.HttpContext.Response.WriteAsync(
                    """
                    {"status":429,"title":"Çok fazla istek","detail":"Çok hızlı istek gönderiyorsun. Biraz bekleyip tekrar dener misin?"}
                    """,
                    cancellationToken);
            };
        });
    }

    private static RateLimitPartition<string> FixedWindowPerIp(HttpContext httpContext, Limit limit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            // IP basina bolme: tek bir ziyaretci butun kotayi yiyemesin.
            // Ters vekil arkasinda calisilacaksa buranin X-Forwarded-For'u
            // okumasi icin ForwardedHeaders middleware'i eklenmelidir.
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmeyen",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit.PermitLimit,
                Window = limit.Window,

                // Kuyruk yok: bekletilen bir istek, reddedilen bir istekten
                // daha kotu bir deneyimdir.
                QueueLimit = 0
            });

    private sealed record Limit(int PermitLimit, TimeSpan Window)
    {
        public static Limit From(IConfigurationSection section, int permitLimit, int windowSeconds) =>
            new(
                section.GetValue("PermitLimit", permitLimit),
                TimeSpan.FromSeconds(section.GetValue("WindowSeconds", windowSeconds)));
    }
}
