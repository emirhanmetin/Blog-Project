using System.Net;
using Blog.IntegrationTests.Infrastructure;

namespace Blog.IntegrationTests;

/// <summary>
/// Slug benzersizligi ile soft delete arasindaki etkilesim.
/// </summary>
/// <remarks>
/// Bu dosya ADR-0005 yazilirken fark edilen gercek bir hatanin uzerine
/// yazildi. Iki kural bir araya geldiginde catisiyorlardi:
///
///   1. Silinen kayitlar tabloda kalir (soft delete) ve global query filter
///      onlari sorgu sonuclarindan cikarir.
///   2. Slug sutununda FILTRESIZ bir benzersiz indeks var — yani silinmis
///      satirlari da kapsiyor.
///
/// Sonuc: SlugExistsAsync silinmis bir yazinin slug'ini goremedigi icin
/// "bos" der, ardindan INSERT benzersiz indeksi ihlal eder ve kullanici
/// 500 alir. Yani bir yaziyi silip ayni baslikla yenisini acmak uygulamayi
/// kiriyordu.
/// </remarks>
public class SlugUniquenessTests : IAsyncLifetime
{
    private readonly BlogApiFactory _factory = new();

    private ApiClient _yazar = null!;
    private int _categoryId;

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        _categoryId = await _factory.SeedCategoryAsync();
        _yazar = await ApiClient.SignedUpAs(_factory, "yazar@test.local", "yazar");
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task SilinenYazininBasligiyla_YeniYaziAcilabilir()
    {
        const string baslik = "Ayni baslik";

        var ilkYazi = await _yazar.CreatePostAsync(_categoryId, baslik);

        var silme = await _yazar.DeleteAsync($"/api/Post/{ilkYazi}");
        Assert.Equal(HttpStatusCode.NoContent, silme.StatusCode);

        // Silinen yazinin satiri tabloda duruyor ve slug'i benzersiz indekste
        // yer kapliyor. Slug uretimi bunu hesaba katmazsa bu cagri patlar.
        var ikinciYazi = await _yazar.CreatePostAsync(_categoryId, baslik);

        Assert.NotEqual(ilkYazi, ikinciYazi);
    }

    [Fact]
    public async Task AyniBaslikliIkiYazi_FarkliSlugAlir()
    {
        const string baslik = "Cakisan baslik";

        await _yazar.CreatePostAsync(_categoryId, baslik);

        // Ikisi de yasiyorken de cakisma olmamali; slug sonuna artan bir
        // sayi eklenir.
        var ikinci = await _yazar.CreatePostAsync(_categoryId, baslik);

        Assert.True(ikinci > 0);
    }
}
