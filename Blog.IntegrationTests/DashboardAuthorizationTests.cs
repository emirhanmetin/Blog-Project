using System.Net;
using System.Net.Http.Json;
using Blog.Application.Common.Identity;
using Blog.Application.DTOs;
using Blog.IntegrationTests.Infrastructure;

namespace Blog.IntegrationTests;

/// <summary>
/// Yonetici panelinin rol bazli kapisi.
/// </summary>
/// <remarks>
/// Projedeki iki farkli yetkilendirme bicimini bir arada gostermek icin
/// degerli: yazi/yorum uclarinda karar KAYIT BAZINDA verilir ve servis
/// katmanindadir; burada karar ROL BAZINDADIR ve nitelikle verilir. Ikisinin
/// ayni yerde yasamamasi bilincli bir tercih (bkz. ADR-0003).
/// </remarks>
public class DashboardAuthorizationTests : IAsyncLifetime
{
    private readonly BlogApiFactory _factory = new();

    private int _categoryId;

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        _categoryId = await _factory.SeedCategoryAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task GirisYapmamisIstek_401_Alir()
    {
        var response = await _factory.CreateClient().GetAsync("/api/Dashboard");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SiradanUye_403_Alir()
    {
        var uye = await ApiClient.SignedUpAs(_factory, "uye@test.local", "uye");

        var response = await uye.GetAsync("/api/Dashboard");

        // 401 degil 403: kim oldugunu biliyoruz, yetkisi yok.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_OzetiGorebilir()
    {
        var yazar = await ApiClient.SignedUpAs(_factory, "yazar@test.local", "yazar");
        await yazar.CreatePostAsync(_categoryId, "Panelde gorunecek yazi");

        var admin = await ApiClient.SignedUpAs(_factory, "admin@test.local", "yonetici");
        await _factory.AddToRoleAsync("admin@test.local", Roles.Admin);

        // Rol token'a yazildigi icin yeni bir token gerekiyor.
        var adminYeniToken = await ApiClient.SignedInAs(_factory, "admin@test.local");

        var response = await adminYeniToken.GetAsync("/api/Dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var ozet = await response.Content.ReadFromJsonAsync<DashboardDTO>();

        Assert.NotNull(ozet);
        Assert.True(ozet!.TotalPosts >= 1);
        Assert.True(ozet.TotalCategories >= 1);
        Assert.Contains(ozet.CategoryUsage, kullanim => kullanim.PostCount >= 1);

        // Admin gibi davranmayan bir istekci de olsa panel butun yazilari
        // sayar; ozet kisiye gore degil sisteme gore bir gorunumdur.
        Assert.NotEmpty(ozet.MostRead);
    }
}
