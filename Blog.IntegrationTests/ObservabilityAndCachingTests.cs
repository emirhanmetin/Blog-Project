using System.Net;
using System.Net.Http.Json;
using Blog.Application.DTOs;
using Blog.IntegrationTests.Infrastructure;

namespace Blog.IntegrationTests;

/// <summary>
/// Korelasyon kimligi, saglik uclari ve cikti onbellegi.
/// </summary>
public class ObservabilityAndCachingTests : IAsyncLifetime
{
    private readonly BlogApiFactory _factory = new();

    private int _categoryId;

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        _categoryId = await _factory.SeedCategoryAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    // -----------------------------------------------------------------------
    // Korelasyon kimligi
    // -----------------------------------------------------------------------

    [Fact]
    public async Task HerCevap_KorelasyonKimligiBasligiTasir()
    {
        var response = await _factory.CreateClient().GetAsync("/api/Post");

        Assert.True(
            response.Headers.Contains("X-Correlation-Id"),
            "Her cevap X-Correlation-Id basligi tasimali.");
    }

    [Fact]
    public async Task IstemcininGonderdigiKorelasyonKimligi_Korunur()
    {
        var http = _factory.CreateClient();
        const string gelenKimlik = "musteri-destek-kaydi-12345";

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/Post");
        request.Headers.Add("X-Correlation-Id", gelenKimlik);

        var response = await http.SendAsync(request);

        // Bir istek birden fazla servisten geciyorsa zincir kopmamali.
        Assert.Equal(gelenKimlik, response.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task HataGovdesi_KorelasyonKimliginiIcerir()
    {
        var response = await _factory.CreateClient().GetAsync("/api/Post/999999");

        // 404 govdesinde kimlik olmali ki kullanicinin ekranindaki deger
        // dogrudan log'da aranabilsin.
        var basliktakiKimlik = response.Headers.GetValues("X-Correlation-Id").Single();
        var govde = await response.Content.ReadAsStringAsync();

        // NotFound() ProblemDetails uretir; govde bos degilse kimlik icermeli.
        if (!string.IsNullOrWhiteSpace(govde))
            Assert.Contains(basliktakiKimlik, govde);
    }

    [Fact]
    public async Task AsiriUzunKorelasyonKimligi_Kirpilir()
    {
        var http = _factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/Post");
        request.Headers.Add("X-Correlation-Id", new string('a', 500));

        var response = await http.SendAsync(request);

        // Istemciden gelen deger log'a yaziliyor; sinirsiz uzunluk log
        // dosyasini sisirmek icin bedava bir arac olurdu.
        Assert.True(response.Headers.GetValues("X-Correlation-Id").Single().Length <= 64);
    }

    // -----------------------------------------------------------------------
    // Saglik uclari
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData("/health")]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task SaglikUclari_200_Doner(string yol)
    {
        var response = await _factory.CreateClient().GetAsync(yol);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // -----------------------------------------------------------------------
    // Cikti onbellegi
    // -----------------------------------------------------------------------

    [Fact]
    public async Task Onbellek_KullaniciyaOzelCanEditAlaniniSIZDIRMAZ()
    {
        // Bu testin varlik sebebi bir tuzak: PostDTO kullaniciya ozel bir alan
        // tasiyor (CanEdit). Liste uclari onbellege alindigi icin, onbellek
        // kullaniciya gore ayristirilmasaydi yazarin "bunu duzenleyebilirsin"
        // bilgisi butun ziyaretcilere gosterilirdi.
        var ayse = await ApiClient.SignedUpAs(_factory, "ayse2@test.local", "ayse2");
        await ayse.CreatePostAsync(_categoryId, "Ayse'nin onbellek yazisi");

        // Once anonim istek: onbellegi doldurur.
        var anonimCevap = await _factory.CreateClient().GetAsync("/api/Post");
        var anonimListe = await anonimCevap.Content.ReadFromJsonAsync<PagedResult<PostDTO>>();

        // Sonra sahibinin istegi: onbellekten anonim cevabi ALMAMALI.
        var sahipCevap = await ayse.GetAsync("/api/Post");
        var sahipListe = await sahipCevap.Content.ReadFromJsonAsync<PagedResult<PostDTO>>();

        Assert.NotNull(anonimListe);
        Assert.NotNull(sahipListe);

        Assert.All(anonimListe!.Items, post =>
            Assert.False(post.CanEdit, "Anonim ziyaretci hicbir yaziyi duzenleyemez."));

        Assert.Contains(sahipListe!.Items, post => post.CanEdit);
    }

    [Fact]
    public async Task YeniYazi_OnbellegiTemizler_ListedeHemenGorunur()
    {
        var ayse = await ApiClient.SignedUpAs(_factory, "ayse3@test.local", "ayse3");

        // Onbellegi doldur.
        await _factory.CreateClient().GetAsync("/api/Post");

        await ayse.CreatePostAsync(_categoryId, "Onbellek temizleme yazisi");

        var cevap = await _factory.CreateClient().GetAsync("/api/Post");
        var liste = await cevap.Content.ReadFromJsonAsync<PagedResult<PostDTO>>();

        // Sureli onbellek tek basina yeterli olsaydi bu yazi otuz saniye
        // boyunca listede gorunmezdi.
        Assert.NotNull(liste);
        Assert.Contains(liste!.Items, post => post.Title == "Onbellek temizleme yazisi");
    }
}
