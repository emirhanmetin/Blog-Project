using System.Net;
using System.Net.Http.Json;
using Blog.Application.DTOs;
using Blog.IntegrationTests.Infrastructure;

namespace Blog.IntegrationTests;

/// <summary>
/// Sahiplik kurallarinin uctan uca dogrulanmasi.
/// </summary>
/// <remarks>
/// Birim testleri kuralin servis icinde dogru yazildigini gosterir. Bu
/// dosya baska bir soruyu cevaplar: kural gercek bir HTTP istegi geldiginde
/// de isliyor mu? Aradaki fark onemlidir — kapatilan guvenlik acigi
/// (OWASP: Broken Object Level Authorization) tam olarak "kimlik dogrulandi,
/// demek ki yetkili" varsayiminda yasiyordu. Burada iki ayri kullanici
/// gercekten kayit olur, gercekten token alir ve biri otekinin yazisina
/// dokunmaya calisir.
/// </remarks>
public class PostAuthorizationTests : IAsyncLifetime
{
    private readonly BlogApiFactory _factory = new();

    private ApiClient _ayse = null!;
    private ApiClient _mehmet = null!;
    private int _categoryId;
    private int _ayseninYazisi;

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();

        _categoryId = await _factory.SeedCategoryAsync();

        _ayse = await ApiClient.SignedUpAs(_factory, "ayse@test.local", "ayse");
        _mehmet = await ApiClient.SignedUpAs(_factory, "mehmet@test.local", "mehmet");

        _ayseninYazisi = await _ayse.CreatePostAsync(_categoryId, "Ayse'nin yazisi");
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static UpdatePostDTO Guncelleme(int categoryId) => new()
    {
        Title = "Ele gecirilmis baslik",
        Content = "Bu icerik baskasi tarafindan yazilmaya calisiliyor.",
        Summary = "Izinsiz guncelleme denemesi.",
        CategoryId = categoryId
    };

    // -----------------------------------------------------------------------
    // Asil senaryo
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Mehmet_AyseninYazisiniGuncelleyemez_403()
    {
        var response = await _mehmet.PutAsync(
            $"/api/Post/{_ayseninYazisi}", Guncelleme(_categoryId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Mehmet_AyseninYazisiniSilemez_403()
    {
        var response = await _mehmet.DeleteAsync($"/api/Post/{_ayseninYazisi}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Mehmet_BasarisizDenemesindenSonra_YaziDEGISMEDEN_Kalir()
    {
        await _mehmet.PutAsync($"/api/Post/{_ayseninYazisi}", Guncelleme(_categoryId));

        // 403 donmesi yeterli degil: yazinin gercekten dokunulmamis oldugunu
        // da gormek gerekir.
        var response = await _ayse.GetAsync($"/api/Post/{_ayseninYazisi}");
        var post = await response.Content.ReadFromJsonAsync<PostDTO>();

        Assert.NotNull(post);
        Assert.Equal("Ayse'nin yazisi", post!.Title);
    }

    [Fact]
    public async Task Ayse_KendiYazisiniGuncelleyebilir_204()
    {
        var response = await _ayse.PutAsync($"/api/Post/{_ayseninYazisi}", new UpdatePostDTO
        {
            Title = "Ayse'nin guncellenmis yazisi",
            Content = "Ayse kendi yazisinin icerigini degistirebilir.",
            Summary = "Guncellenmis ozet.",
            CategoryId = _categoryId
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // -----------------------------------------------------------------------
    // Kimlik dogrulama katmani
    // -----------------------------------------------------------------------

    [Fact]
    public async Task TokensizIstek_401_Doner()
    {
        var anonim = ApiClient.Anonymous(_factory);

        var response = await anonim.PutAsync(
            $"/api/Post/{_ayseninYazisi}", Guncelleme(_categoryId));

        // 401 ile 403 arasindaki fark bilinclidir: "kim oldugunu bilmiyorum"
        // ile "kim oldugunu biliyorum ama yetkin yok" ayni sey degildir.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TokensizIstek_YaziOlusturamaz_401()
    {
        var anonim = ApiClient.Anonymous(_factory);

        var response = await anonim.PostAsync("/api/Post", new CreatePostDTO
        {
            Title = "Izinsiz yazi",
            Content = "Giris yapmamis biri tarafindan olusturulmaya calisiliyor.",
            Summary = "Izinsiz olusturma denemesi.",
            CategoryId = _categoryId
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // -----------------------------------------------------------------------
    // Hata bicimi
    // -----------------------------------------------------------------------

    [Fact]
    public async Task YetkisizIstek_ProblemDetailsGovdesiDoner()
    {
        var response = await _mehmet.DeleteAsync($"/api/Post/{_ayseninYazisi}");

        // Hatalarin tek ve standart bir bicimde donmesi (RFC 9457) bir
        // API'nin tuketilebilirligini belirler; bu yuzden test ediliyor.
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsBody>();

        Assert.NotNull(problem);
        Assert.Equal(403, problem!.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Title));
    }

    private sealed class ProblemDetailsBody
    {
        public string? Title { get; set; }
        public int Status { get; set; }
        public string? Detail { get; set; }
    }
}
