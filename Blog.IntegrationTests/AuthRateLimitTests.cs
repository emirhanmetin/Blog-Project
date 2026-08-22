using System.Net;
using System.Net.Http.Json;
using Blog.Application.DTOs;
using Blog.IntegrationTests.Infrastructure;

namespace Blog.IntegrationTests;

/// <summary>
/// Kimlik dogrulama uclarindaki hiz siniri.
/// </summary>
/// <remarks>
/// Onceki surumde hiz siniri yalnizca sohbet ucundaydi; giris ucu sinirsiz
/// denemeye acikti. ASP.NET Core Identity'nin lockout mekanizmasi hesap
/// basina calisir ve bu, cok sayida hesabi tarayan bir betigi durdurmaz.
/// IP basina hiz siniri o bosluğu kapatir.
///
/// Sinir bu testte bilincli olarak dusuk tutuluyor (3 istek): amac degerin
/// kendisini degil, mekanizmanin gercekten devrede oldugunu dogrulamak.
/// </remarks>
public class AuthRateLimitTests : IAsyncLifetime
{
    private const int PermitLimit = 3;

    private readonly BlogApiFactory _factory = new(new Dictionary<string, string?>
    {
        ["RateLimiting:Auth:PermitLimit"] = PermitLimit.ToString(),
        ["RateLimiting:Auth:WindowSeconds"] = "300"
    });

    public Task InitializeAsync() => _factory.InitializeDatabaseAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static LoginRequest YanlisParola() => new()
    {
        Email = "saldirgan@test.local",
        Password = "yanlis-parola-denemesi"
    };

    [Fact]
    public async Task ArtArdaGirisDenemesi_SinirAsilinca_429_Doner()
    {
        var http = _factory.CreateClient();

        // Sinira kadar olan denemeler 401 doner: kimlik dogrulanamadi.
        for (var deneme = 1; deneme <= PermitLimit; deneme++)
        {
            var izinli = await http.PostAsJsonAsync("/api/Auth/login", YanlisParola());

            Assert.Equal(HttpStatusCode.Unauthorized, izinli.StatusCode);
        }

        // Siniri asan deneme artik degerlendirilmiyor bile.
        var reddedilen = await http.PostAsJsonAsync("/api/Auth/login", YanlisParola());

        Assert.Equal(HttpStatusCode.TooManyRequests, reddedilen.StatusCode);
    }

    [Fact]
    public async Task SinirAsilinca_RetryAfterBasligiGonderilir()
    {
        var http = _factory.CreateClient();

        for (var deneme = 0; deneme <= PermitLimit; deneme++)
            await http.PostAsJsonAsync("/api/Auth/login", YanlisParola());

        var reddedilen = await http.PostAsJsonAsync("/api/Auth/login", YanlisParola());

        Assert.Equal(HttpStatusCode.TooManyRequests, reddedilen.StatusCode);

        // Istemciye ne zaman tekrar deneyebilecegini soylemek RFC 9110'un
        // 429 icin onerdigi davranistir.
        Assert.True(
            reddedilen.Headers.Contains("Retry-After"),
            "429 cevabi Retry-After basligi tasimali.");
    }

    [Fact]
    public async Task SinirAsilinca_ProblemDetailsGovdesiDoner()
    {
        var http = _factory.CreateClient();

        for (var deneme = 0; deneme <= PermitLimit; deneme++)
            await http.PostAsJsonAsync("/api/Auth/login", YanlisParola());

        var reddedilen = await http.PostAsJsonAsync("/api/Auth/login", YanlisParola());

        Assert.Equal("application/problem+json", reddedilen.Content.Headers.ContentType?.MediaType);

        var govde = await reddedilen.Content.ReadAsStringAsync();

        Assert.Contains("429", govde);
    }
}
