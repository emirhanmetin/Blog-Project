using Blog.Application.Abstractions.Identity;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Chat;
using Blog.Application.DependencyInjection;
using Blog.Infrastructure.DependencyInjection;
using Blog.WebUI.Identity;
using Blog.WebUI.Middleware;
using Blog.WebUI.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Bilesim koku. Her katman kendi kayitlarindan sorumludur; bu dosya yalnizca
// onlari bir araya getirir. DbContext, UserManager, imzalama anahtari gibi
// altyapi ayrintilari burada gorunmez.
// ---------------------------------------------------------------------------
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Sohbet botunun site hakkinda soyledikleri koda gomulu degil yapilandirmada.
// Bolum tanimli degilse makul varsayilanlar gecerli olur; bot yapilandirma
// eksik diye susmaz.
builder.Services.AddSingleton(
    builder.Configuration.GetSection(SiteInfo.SectionName).Get<SiteInfo>() ?? SiteInfo.Default);

// Sohbet ucu projedeki en pahali uctur: tek bir istek arama sorgularina ve
// bir dil modeli cagrisina donusebilir.
builder.Services.AddApiRateLimiting(builder.Configuration);

// ICurrentUser'in HTTP karsiligi sunum katmanina aittir.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// Tum hatalar tek bir yerde ProblemDetails'e cevrilir (RFC 9457).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Blog Project API",
        Version = "v1",
        Description = "Clean Architecture ile katmanlanmis blog REST API'si. JWT kimlik dogrulama kullanir."
    });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "JWT Authentication",
        Description = "Enter your JWT token",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, securityScheme);
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference(
                JwtBearerDefaults.AuthenticationScheme,
                document,
                null),
            []
        }
    });
});

// ---------------------------------------------------------------------------
// CORS. Izinli origin'ler yapilandirmadan okunur.
//
// Arayuz API ile ayni kokenden sunuldugu icin uygulamanin kendisi CORS'a
// ihtiyac duymaz; bu politika yalnizca API'yi baska bir yerden tuketmek
// isteyen istemciler icindir. Bu yuzden varsayilan "hicbiri"dir:
// yapilandirmada origin tanimli degilse tarayici kaynakli capraz istekler
// reddedilir. Onceki hal AllowAnyOrigin idi — yani herhangi bir sitedeki
// herhangi bir sayfa API'ye tarayici uzerinden istek atabiliyordu.
// ---------------------------------------------------------------------------
const string CorsPolicyName = "BlogApiCors";

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, corsPolicyBuilder =>
    {
        if (allowedOrigins.Length == 0)
            return;

        corsPolicyBuilder
            .WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            // Kimlik bilgisi tasiyan capraz istekler acikca izinli origin'ler
            // olmadan mumkun olmamalidir; AllowAnyOrigin ile bir arada
            // kullanilmasi zaten tarayici tarafindan reddedilirdi.
            .AllowCredentials();
    });
});

var app = builder.Build();

// Istisna cevirici en basta: altindaki tum middleware'lerin hatalarini yakalar.
app.UseExceptionHandler();
app.UseStatusCodePages();

// HTTPS yonlendirmesi ortama gore DEGIL yapilandirmaya gore aciliyor.
//
// Gerekce: "Production'da calismak" ile "TLS'i kendi sonlandirmak" ayni sey
// degildir. Container icinde TLS'i genellikle onundeki ters vekil sonlandirir;
// boyle bir kurulumda uygulamanin kendi kendine https'e yonlendirmesi,
// publish edilmemis bir porta yonlendirme demektir ve tum istekleri kirar.
// Onceki surumde bu yuzden docker-compose ortami Development'a sabitliyordu —
// yani bir dagitim ayrintisi yuzunden uygulama uretimde gelistirme kipinde
// calisiyordu. Karar artik dogru yerde veriliyor.
var useHttpsRedirection = builder.Configuration.GetValue(
    "Security:UseHttpsRedirection",
    defaultValue: !app.Environment.IsDevelopment());

if (useHttpsRedirection)
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Swagger her ortamda acik. Bu bir gozden kacma degil bilincli tercih:
// proje bir portfolyo/demo urunu ve API'nin kesfedilebilir olmasi
// isteniyor. Kapali bir kurulum icin tek satirlik bir kosul yeter.
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Blog API v1"));

// Arayuz wwwroot'tan sunulur: ayri bir sunucu, ayri bir port ve ayri bir
// dagitim adimi olmadan tek "docker compose up" ile calisir.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseCors(CorsPolicyName);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Istemci tarafi yonlendirme: API veya statik dosya olmayan yollar
// index.html'e dusurulur ki sayfa yenilendiginde 404 alinmasin.
app.MapFallbackToFile("index.html");

await InitializeDatabaseAsync(app);

app.Run();

// ---------------------------------------------------------------------------
// Migration + seed. Somut is IDatabaseInitializer'in arkasindadir; burada
// yalnizca "ne zaman calisacagi" ve hata halinde ne olacagi karari verilir.
// ---------------------------------------------------------------------------
static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
        await initializer.InitializeAsync();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while migrating or seeding the database");

        // Bilincli olarak yeniden firlatiliyor: veritabani hazir degilken ayakta
        // kalan bir uygulama her istekte 500 doner ve teshisi zorlastirir. Hizli
        // cokmek, container restart politikasinin devreye girmesini saglar.
        throw;
    }
}

/// <summary>
/// Entegrasyon testlerinin WebApplicationFactory&lt;Program&gt; ile bu
/// derlemeyi hedefleyebilmesi icin gorunur kilindi (yol haritasi 2.1).
/// </summary>
public partial class Program;
