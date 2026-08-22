using Blog.Application.Abstractions.Persistence;
using Blog.Application.Common.Identity;
using Blog.Infrastructure.Identity;
using Blog.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Blog.IntegrationTests.Infrastructure;

/// <summary>
/// Uygulamayi bellekte ayaga kaldirir: gercek middleware zinciri, gercek JWT
/// dogrulamasi, gercek controller'lar, gercek servisler.
/// </summary>
/// <remarks>
/// Yalnizca veritabani degistirilir — SQL Server yerine bellekte bir SQLite.
/// Bunun bir odun oldugu acikca kabul edilmelidir: bu testler SQL uretimini
/// veya SQL Server'a ozgu davranisi dogrulamaz. Dogruladiklari sey, bir
/// HTTP istegi geldiginde kimlik dogrulama, yetkilendirme ve is kurallarinin
/// BIRLIKTE dogru calisip calismadigidir — ki kapatilan guvenlik acigi tam
/// olarak bu katmanlarin arasindaki boslukta yasiyordu.
///
/// Gercek bir SQL Server'a karsi kosmak Testcontainers ile mumkundur; sunum
/// icin bilincli olarak tercih edilmedi, cunku her kosuda bir container
/// baslatmak testleri saniyelerden dakikalara tasir.
/// </remarks>
public sealed class BlogApiFactory : WebApplicationFactory<Program>
{
    // Baglanti acik kaldigi surece yasayan bir bellek veritabani. Kapatilirsa
    // veri kaybolur, bu yuzden fabrika ile ayni omru paylasir.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    private readonly Dictionary<string, string?> _overrides;

    public BlogApiFactory() : this(new Dictionary<string, string?>())
    {
    }

    /// <summary>
    /// Varsayilan test ayarlarinin uzerine yazar. Bir davranisin KENDISINI
    /// test eden siniflar icin: ornegin hiz siniri testi, sinirin gercekten
    /// devreye girdigini gorebilmek icin dusuk bir esik verir.
    /// </summary>
    public BlogApiFactory(Dictionary<string, string?> overrides) => _overrides = overrides;

    /// <summary>
    /// Semayi kurar ve rolleri ekler. IAsyncLifetime bilincli olarak
    /// uygulanmiyor: o arayuzun DisposeAsync'i Task doner, WebApplicationFactory'nin
    /// kendi DisposeAsync'i ise ValueTask — ayni ada sahip iki farkli imza
    /// bir arada duramaz. Cagirmak test sinifinin isi.
    /// </summary>
    public async Task InitializeDatabaseAsync()
    {
        await _connection.OpenAsync();

        // Semayi migration ile degil dogrudan modelden uretiyoruz:
        // migration'lar SQL Server icin yazildi ve SQLite'ta calismaz.
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BlogDbContext>();
        await context.Database.EnsureCreatedAsync();

        await SeedRolesAsync(scope.ServiceProvider);
    }

    public override async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Ayarlar ConfigureAppConfiguration ile DEGIL UseSetting ile veriliyor.
        // Sebep minimal hosting: Program.cs'teki WebApplication.CreateBuilder
        // yapilandirmayi okuyup AddInfrastructure'i cagirdiginda
        // ConfigureAppConfiguration geri cagrimlari henuz calismamis oluyor ve
        // uygulama "ConnectionStrings:DefaultConnection tanimli degil" diyerek
        // aciliyor bile olmuyor. UseSetting degerleri host yapilandirmasina
        // girdigi icin ilk okumada hazirdir.
        var settings = new Dictionary<string, string?>
        {
            // Uygulama bu iki degeri zorunlu tutar ve yoksa acilista patlar;
            // bu davranis bilinclidir, testte de karsilanir.
            ["ConnectionStrings:DefaultConnection"] = "DataSource=:memory:",
            ["JwtSettings:SecretKey"] = "test-ortamina-ozel-en-az-otuz-iki-byte-uzunlugunda-anahtar",
            ["JwtSettings:Issuer"] = "BlogApi.Tests",
            ["JwtSettings:Audience"] = "BlogApi.Tests",
            ["JwtSettings:ExpiryMinutes"] = "60",

            // Testler bir alt surec calistirmamali: sohbet botunun dil modeli
            // tarafi kapali. Bot yine de hazir sorular ve arama yedegiyle calisir.
            ["Claude:Enabled"] = "false",

            // Baslangic yoneticisi testlerde elle olusturulur.
            ["SeedAdmin:Email"] = "",
            ["SeedAdmin:Password"] = "",

            // Testler tek IP'den kosar ve senaryo kurmak icin ust uste kayit
            // ve giris yapar; uretim sinirlari burada senaryoyu keserdi.
            // Sinirin KENDISI ayri bir testte, kendi degerleriyle dogrulanir.
            ["RateLimiting:Auth:PermitLimit"] = "1000",
            ["RateLimiting:Chat:PermitLimit"] = "1000",

            // Container disinda, TLS sonlandiran bir vekil olmadan kosuluyor.
            ["Security:UseHttpsRedirection"] = "false"
        };

        foreach (var (key, value) in _overrides)
            settings[key] = value;

        foreach (var (key, value) in settings)
            builder.UseSetting(key, value);

        builder.ConfigureTestServices(services =>
        {
            ReplaceDatabaseWithSqlite(services);

            // Uretimdeki baslatici migration uygular ve demo verisi ekler;
            // ikisi de bu testlerde istenmeyen davranis. Semayi ve rolleri
            // InitializeAsync kendisi hazirlar.
            services.RemoveAll<IDatabaseInitializer>();
            services.AddScoped<IDatabaseInitializer, NoOpDatabaseInitializer>();
        });
    }

    private void ReplaceDatabaseWithSqlite(IServiceCollection services)
    {
        // AddDbContext yalnizca DbContextOptions kaydetmez; EF, yapilandirma
        // geri cagrimlarini IDbContextOptionsConfiguration<TContext> olarak da
        // biriktirir. Yalnizca DbContextOptions'i silmek yetmez — UseSqlServer
        // cagrisi kayitli kalir ve ikinci saglayiciyla birlikte
        // "Only a single database provider can be registered" hatasini verir.
        // Bu yuzden BlogDbContext'e ait TUM kayitlar temizleniyor.
        var eskiKayitlar = services
            .Where(descriptor =>
                descriptor.ServiceType == typeof(DbContextOptions<BlogDbContext>)
                || descriptor.ServiceType == typeof(DbContextOptions)
                || descriptor.ServiceType == typeof(BlogDbContext)
                || (descriptor.ServiceType.IsGenericType
                    && descriptor.ServiceType.GetGenericArguments() is [var arg]
                    && arg == typeof(BlogDbContext)))
            .ToList();

        foreach (var kayit in eskiKayitlar)
            services.Remove(kayit);

        services.AddDbContext<BlogDbContext>(options =>
        {
            options.UseSqlite(_connection);

            // Model, sutun varsayilanlarinda GETUTCDATE() kullaniyor; bu
            // fonksiyon SQL Server'a aittir ve SQLite'ta yoktur. Modeli test
            // icin uyarlamak, uretim yapilandirmasini test ugruna
            // degistirmekten iyidir.
            options.ReplaceService<IModelCustomizer, SqliteModelCustomizer>();
        });
    }

    /// <summary>
    /// Bir kategori ekler ve kimligini dondurur. Yazi olusturmak var olan bir
    /// kategori gerektirir; kategori ucu ise yalnizca Admin'e acik oldugu icin
    /// veri dogrudan veritabanina yaziliyor.
    /// </summary>
    public async Task<int> SeedCategoryAsync(string name = "Teknoloji")
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

        var category = new Blog.Domain.Entities.Category(
            name,
            $"{name} yazilari.",
            name.ToLowerInvariant());

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        return category.Id;
    }

    /// <summary>
    /// Var olan bir kullaniciyi bir role ekler. Rol iddiasi (claim) token
    /// uretilirken yazildigi icin, cagirandan sonra YENI bir token alinmalidir.
    /// </summary>
    public async Task AddToRoleAsync(string email, string role)
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"'{email}' bulunamadi.");

        await userManager.AddToRoleAsync(user, role);
    }

    private static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private sealed class NoOpDatabaseInitializer : IDatabaseInitializer
    {
        public Task InitializeAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
