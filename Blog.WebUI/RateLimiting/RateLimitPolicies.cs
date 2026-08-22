using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Blog.WebUI.RateLimiting;

/// <summary>
/// Istek hizi sinirlari. Projedeki ilk hiz siniri sohbet ucu icin geldi,
/// cunku tek bir istek zincirin sonunda bir dil modeli cagrisina donusebilir
/// ve bu ucu korumasiz birakmak hem kotayi hem veritabanini acar.
/// </summary>
public static class RateLimitPolicies
{
    public const string Chat = "chat";

    private const int RequestsPerWindow = 10;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddChatRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(Chat, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    // IP basina bolme: tek bir ziyaretci butun kotayi yiyemesin.
                    // Ters vekil arkasinda calisilacaksa buranin
                    // X-Forwarded-For'u okumasi icin ForwardedHeaders
                    // middleware'i eklenmelidir.
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmeyen",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = RequestsPerWindow,
                        Window = Window,

                        // Kuyruk yok: sohbette bekletilen bir istek, reddedilen
                        // bir istekten daha kotu bir deneyimdir.
                        QueueLimit = 0
                    }));

            // Varsayilan 503 yerine 429 ve istemcinin okuyabilecegi bir metin.
            // Arayuzdeki hata ayiklayici "detail" alanini kullaniciya gosterir.
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/problem+json";

                await context.HttpContext.Response.WriteAsync(
                    """
                    {"status":429,"title":"Çok fazla istek","detail":"Çok hızlı soru soruyorsun. Biraz bekleyip tekrar dener misin?"}
                    """,
                    cancellationToken);
            };
        });
}
