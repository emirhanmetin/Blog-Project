using Serilog.Context;

namespace Blog.WebUI.Middleware;

/// <summary>
/// Her istege bir korelasyon kimligi verir ve o istegin urettigi tum log
/// satirlarina bu kimligi isler.
/// </summary>
/// <remarks>
/// Cozdugu somut sorun sudur: kullanici "hata aldim" diye aradiginda elde
/// yalnizca bir zaman damgasi olur ve es zamanli isteklerin log satirlari
/// birbirine karisir. Kimlik hem cevap basliginda (<c>X-Correlation-Id</c>)
/// hem de hata govdesinde dondugu icin, kullanicinin ekranindaki deger
/// dogrudan log'da aranabilir bir anahtar haline gelir.
///
/// Istemci kendi kimligini gonderirse o korunur; boylece bir istek birden
/// fazla servisten geciyorsa zincir kopmaz.
/// </remarks>
internal sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);

        // HttpContext uzerinde tasinir: hata isleyici govdeye yazarken buradan okur.
        context.TraceIdentifier = correlationId;

        // Cevap basligi, cevap gonderilmeye BASLAMADAN once eklenmeli.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        // Bu kapsamda uretilen her log satiri kimligi tasir.
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }

    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HeaderName, out var gelen)
            && !string.IsNullOrWhiteSpace(gelen))
        {
            // Istemciden gelen deger log'a ve basliga yaziliyor; uzunlugu
            // sinirlanmali ki kotu niyetli bir istek log dosyasini sismesin.
            return gelen.ToString()[..Math.Min(gelen.ToString().Length, 64)];
        }

        return context.TraceIdentifier;
    }
}

internal static class CorrelationIdMiddlewareExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app) =>
        app.UseMiddleware<CorrelationIdMiddleware>();
}
