using Blog.Application.Abstractions.Identity;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Chat;
using Blog.Application.DependencyInjection;
using Blog.Infrastructure.DependencyInjection;
using Blog.WebUI.Caching;
using Blog.WebUI.Identity;
using Blog.WebUI.Middleware;
using Blog.WebUI.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Loglama. Varsayilan saglayicinin yerini Serilog aliyor.
//
// Kazanc bicimdedir: metin yerine YAPILANDIRILMIS log. "GET /api/Post 200 in
// 12ms" bir cumledir; aranmasi icin metin eslesmesi gerekir. Ayni satir
// yapilandirilmis olarak yazildiginda StatusCode, Elapsed ve CorrelationId
// birer alandir — "suresi 500 ms'yi asan istekler" diye sorgulanabilir.
//
// Yapilandirma appsettings'ten okunuyor; boylece log seviyesi yeniden
// derlemeden degistirilebilir.
// ---------------------------------------------------------------------------
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "BlogProje")
    .WriteTo.Console());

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

// Ana sayfanin actigi listeler icin cikti onbellegi. Ayrintili gerekce ve
// kullaniciya ozel alanlarin nasil korundugu OutputCachePolicies icinde.
builder.Services.AddApiOutputCache(builder.Configuration);

// ICurrentUser'in HTTP karsiligi sunum katmanina aittir.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// Tum hatalar tek bir yerde ProblemDetails'e cevrilir (RFC 9457).
builder.Services.AddProblemDetails(options =>
{
    // Korelasyon kimligi HER hata govdesine burada ekleniyor.
    //
    // Bunu istisna isleyicisinin icinde yapmak yetmez: NotFound() gibi
    // controller'in kendi dondurdugu durum kodlari istisna uretmez, govdeyi
    // UseStatusCodePages doldurur ve o yol isleyiciye hic ugramaz. Sonuc,
    // bazi hatalarda olan bazilarinda olmayan bir alan olurdu — yani
    // kullaniciya "hata kodunuzu soyleyin" demenin guvenilmez oldugu bir
    // sistem. Tek nokta burasi.
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier;
    };
});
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

// Korelasyon kimligi her seyden once: altindaki her middleware'in urettigi
// log satiri kimligi tasisin, istisna isleyicisi de dahil.
app.UseCorrelationId();

// Istek basina tek satir ozet log (metot, yol, durum kodu, sure). Kendi elle
// yazilmis loglarimizin yerine gecmez, onlarin cercevesini kurar.
app.UseSerilogRequestLogging(options =>
{
    // Saglik kontrolleri saniyede bir kosar; Information seviyesinde
    // loglanmalari gercek trafigi gorunmez kilar.
    options.GetLevel = (httpContext, elapsed, exception) =>
        exception is not null ? LogEventLevel.Error
        : httpContext.Response.StatusCode >= 500 ? LogEventLevel.Error
        : httpContext.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose
        : LogEventLevel.Information;
});

// Istisna cevirici: altindaki tum middleware'lerin hatalarini yakalar.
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

// Onbellek kimlik dogrulamadan ONCE: onbellekten karsilanan bir istek
// asagidaki hicbir middleware'i mesgul etmesin. Kullaniciya ozel alanlarin
// nasil korundugu OutputCachePolicies'te anlatiliyor.
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ---------------------------------------------------------------------------
// Saglik uclari. Tek bir /health yeterli degil, cunku iki farkli soru var:
//
//   /health/live   "Surec ayakta mi?" Bagimliliklara BAKMAZ. Container
//                  yoneticisi buna hayir cevabi alirsa sureci yeniden
//                  baslatir — veritabani gecici olarak erisilemez oldugu icin
//                  saglikli bir sureci oldurmek ise yaramaz, zarar verir.
//
//   /health/ready  "Istek alabilir mi?" Veritabanina bakar. Hayir cevabi
//                  "trafik gonderme" demektir, "oldur" degil.
//
// /health ikisinin toplamidir ve geriye donuk uyumluluk icin duruyor.
// ---------------------------------------------------------------------------
app.MapHealthChecks("/health");

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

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
