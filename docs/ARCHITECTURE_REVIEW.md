# BlogProje — Mimari & Kod Kalitesi Analizi

> Bakış açısı: Kıdemli Software Architect / Senior Backend Developer
> Kapsam: `Blog.Domain`, `Blog.Application`, `Blog.Infrastructure`, `Blog.WebUI`, test projeleri
> Tarih: 2026-07-28

---

## 0. Yönetici Özeti

Proje **doğru bir iskelete sahip**: 4 katmanlı Clean Architecture ayrımı, Repository + Unit of Work, EF Core `IEntityTypeConfiguration` ayrıştırması, rich domain modeli denemesi (private setter + factory constructor + invariant koruyan `SetX` metotları), global query filter ile soft delete, JWT + Identity. Bu, "junior tutorial projesi" seviyesinin üzerinde bir başlangıç.

Ancak **mimari kararlar yarım kalmış**: katmanlar var ama sızıntılar var, Repository var ama Specification yok, servis katmanı var ama sadece repository'ye pass-through yapan bir *middle man*, soft delete var ama tutarsız uygulanmış, encapsulation `Post`'ta var `Comment`'te yok.

En kritik nokta şu: **mevcut haliyle bu proje bir mülakatta "pattern bildiğini" değil, "pattern isimlerini duyduğunu" gösterir.** Aşağıdaki maddeler bu farkı kapatmak için tasarlandı.

### 0.1 Önce Şunları Düzelt — Tespit Edilen Gerçek Hatalar

Bunlar "stil önerisi" değil, **çalışan koddaki fonksiyonel hatalar**. Mülakatta kod incelenirse ilk bulunacak şeyler bunlar.

| # | Hata | Konum | Etki |
|---|------|-------|------|
| B1 | `UpdateAsync` kategori değişikliğini **hiç uygulamıyor**. `categoryId` doğrulanıyor ama `post.CategoryId` asla set edilmiyor. `Post`'ta `SetCategory` metodu yok. | `Blog.Application/Services/PostService.cs:99-112` | Kullanıcı kategori değiştirir, API 204 döner, hiçbir şey değişmez. Sessiz veri kaybı. |
| B2 | `MarkAsUpdated()` **hiçbir yerden çağrılmıyor**. `UpdatedAt` her zaman `null`. | `Blog.Domain/Common/BaseEntity.cs:14` | Tüm DTO'larda `UpdatedAt: null`. Audit alanı ölü kod. |
| B3 | `PostDTO.CommentCount` **her zaman 0**. `GetAllAsync`/`GetLatestPostsAsync`/`GetPostsByCategoryAsync` `Comments` navigation'ı `Include` etmiyor. | `Blog.WebUI/Controllers/PostController.cs:212` | API yanlış veri döndürüyor. |
| B4 | `PostDTO.CategoryName` **her zaman `"Unknown"`** (sadece `GetBySlug` hariç). Sadece `GetBySlugAsync` `Include(x => x.Category)` yapıyor. | `Blog.WebUI/Controllers/PostController.cs:209` | Aynı — API yanlış veri döndürüyor. Ayrıca `"Unknown"` magic string. |
| B5 | `Repository<T>.GetByIdAsync` **`FindAsync` kullanıyor**. `FindAsync` global query filter'ları uygulamaz → soft-delete edilmiş kayıtlar geri döner. | `Blog.Infrastructure/.../Repository.cs:24` | `DeleteAsync(5)` sonrası `GetByIdAsync(5)` hâlâ kaydı döndürür. Soft delete kırık. |
| B6 | `CommentService.DeleteAllByPostIdAsync` **hard delete** yapıyor (`_commentRepository.Delete`), oysa `DeleteAsync` soft delete yapıyor. | `Blog.Application/Services/CommentService.cs:113` | Aynı entity için iki farklı silme semantiği. Veri kalıcı kayboluyor. |
| B7 | `UnitOfWork.DisposeAsync()` **DI'ın sahibi olduğu `DbContext`'i dispose ediyor**. `IUnitOfWork : IAsyncDisposable` olduğu için herhangi bir `await using` kullanımı, request'in geri kalanında DbContext'i öldürür. | `Blog.Infrastructure/.../UnitOfWork.cs:32-36` | `ObjectDisposedException` bombası. Ownership ihlali. |
| B8 | N+1 sorgu: `CategoryController.GetAll` her kategori için ayrı `GetPostCountAsync` çağırıyor, o da `Include(c => c.Posts)` ile **tüm post'ları belleğe çekip** `.Count` alıyor. | `CategoryController.cs:29-33` + `CategoryService.cs:113-117` | 50 kategori = 51 sorgu + tüm post tablosu RAM'de. |
| B9 | `PostService.GetCommentCountAsync` tüm yorumları çekip `.Count` alıyor, `CountAsync` yok. | `PostService.cs:161-162` | Aynı problem, daha küçük ölçekte. |
| B10 | `appsettings.json` içinde **JWT SecretKey ve connection string commit edilmiş**. | `Blog.WebUI/appsettings.json` | Güvenlik açığı. Git geçmişinden de temizlenmeli. |
| B11 | `BlogDbContext`'te parametresiz ctor + `OnConfiguring` içinde **hardcoded** `"Server=YOUR_SERVER;..."`. | `BlogDbContext.cs:10, 22-23` | Config sızıntısı; yanlış connection ile sessizce çalışma riski. |
| B12 | `AddIdentity()` default authentication scheme'i **Cookie**'ye set eder; sonra `AddAuthentication()` JWT'ye çevirir. Bu bilinen bir çakışmadır. API için `AddIdentityCore` kullanılmalı. | `ServiceRegistration.cs:40` + `Program.cs:24` | Sürpriz redirect / 302 davranışları. |
| B13 | `AllowAnyOrigin()` CORS politikası **production dahil** her ortamda aktif; Swagger da production'da açık. | `Program.cs:78-87, 99` | Güvenlik. |

### 0.2 Repo Hijyeni (Portföy İçin Kritik)

Bunlar kod kalitesi değil ama **GitHub'da profili ilk 5 saniyede değerlendiren** kişinin gördüğü şeyler:

- **`.gitignore` bir KLASÖR, dosya değil.** Bu yüzden hiçbir şey ignore edilmiyor.
- **473 adet `bin/` ve `obj/` dosyası git'e commit edilmiş.** Ayrıca `.vs/` klasörü (Visual Studio cache, `.suo`, copilot session dosyaları dahil).
- **`README.md` yok.**
- **`.github/workflows/` klasörü boş** — CI yok.
- **`BlogProje/`** projesi solution'a dahil değil, sadece `"Hello World!"` döndüren ölü bir proje.
- Tek commit: `"My First Commit"` — commit geçmişi anlatılabilir değil.
- Dosya adı hataları: `CategoryDTO.cs.cs` (çift uzantı), `ICategoryServices.cs` içinde `ICategoryService`, `UnitTest1.cs`.
- Namespace ≠ klasör: `Abstractions/Services/` altındaki dosyalar `Blog.Application.Services` namespace'inde.

---

# 1. SOLID Analizi

## 1.1 SRP — Single Responsibility Principle

### İhlal 1.1.A — `AuthController` beş ayrı sorumluluğu taşıyor

**Mevcut durum**
`Blog.WebUI/Controllers/AuthController.cs` şunları birlikte yapıyor:
1. HTTP request/response yönetimi
2. Kullanıcı arama ve parola doğrulama (`UserManager`)
3. **JWT token üretimi** (`GenerateJwtTokenAsync` — 30 satır kriptografi + claim inşası)
4. Konfigürasyon okuma (`IConfiguration.GetSection("JwtSettings")`)
5. Rol atama ve hata mesajı formatlama

**Sorun**
Bir controller'ın değişme sebebi **tek** olmalı: HTTP sözleşmesi değiştiğinde. Burada token süresi değişse, imzalama algoritması değişse, refresh token eklense — hepsinde bu controller değişir. Ayrıca token üretimi **Infrastructure** sorumluluğudur, Presentation'da olmamalı. `Blog.WebUI` doğrudan `Blog.Infrastructure.Identity.ApplicationUser`'a bağımlı hale gelmiş.

**İlgili prensip/pattern**
SRP + DIP + Facade

**Refactoring adımları**
1. `Blog.Application/Abstractions/Security/IJwtTokenGenerator.cs` arayüzünü tanımla (Application katmanında, soyutlama olarak).
2. `Blog.Infrastructure/Security/JwtTokenGenerator.cs` implementasyonunu yaz.
3. JWT ayarlarını `IOptions<JwtOptions>` ile bind et — `IConfiguration` string indeksleme yerine typed options.
4. Kullanıcı işlemlerini `IIdentityService` arkasına al; controller `ApplicationUser`'ı hiç görmesin.
5. Controller sadece `IAuthService.LoginAsync(request)` çağırsın.

**Örnek kod**

```csharp
// Blog.Application/Abstractions/Security/IJwtTokenGenerator.cs
namespace Blog.Application.Abstractions.Security;

public interface IJwtTokenGenerator
{
    JwtToken Generate(string userId, string email, string userName, IEnumerable<string> roles);
}

public readonly record struct JwtToken(string Value, DateTime ExpiresAtUtc);
```

```csharp
// Blog.Infrastructure/Security/JwtOptions.cs
public sealed class JwtOptions
{
    public const string SectionName = "JwtSettings";

    [Required] public string SecretKey { get; init; } = null!;
    [Required] public string Issuer    { get; init; } = null!;
    [Required] public string Audience  { get; init; } = null!;
    public int ExpirationMinutes       { get; init; } = 60;
}

// Blog.Infrastructure/Security/JwtTokenGenerator.cs
internal sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _clock;

    public JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider clock)
        => (_options, _clock) = (options.Value, clock);

    public JwtToken Generate(string userId, string email, string userName, IEnumerable<string> roles)
    {
        var key         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt   = _clock.GetUtcNow().UtcDateTime.AddMinutes(_options.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub,   userId),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            new(ClaimTypes.Name,               userName)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer:             _options.Issuer,
            audience:           _options.Audience,
            claims:             claims,
            expires:            expiresAt,
            signingCredentials: credentials);

        return new JwtToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
```

```csharp
// Controller artık 4 satır:
[HttpPost("login")]
public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
{
    var result = await _authService.LoginAsync(request, ct);
    return result.IsSuccess ? Ok(result.Value) : Unauthorized(result.Error);
}
```

**Sağladığı avantajlar**
- Token üretimi **unit test edilebilir** hale gelir (`TimeProvider.System` yerine `FakeTimeProvider` verip expiry doğrulaması yazabilirsin).
- `IOptions` + `ValidateOnStart` sayesinde eksik config **uygulama açılışında** patlar, ilk login denemesinde değil.
- Presentation katmanı Infrastructure'a bağımlılıktan kurtulur → gerçek Clean Architecture.
- Refresh token eklerken controller'a hiç dokunmazsın (OCP).

**Mülakatta nasıl anlatılır**
> "Auth controller'ı incelediğimde HTTP, kimlik doğrulama, token kriptografisi ve konfigürasyon okuma tek sınıfta toplanmıştı. Token üretimini `IJwtTokenGenerator` arkasına aldım — arayüz Application'da, implementasyon Infrastructure'da. Böylece hem Dependency Inversion'ı sağladım hem de `TimeProvider` enjekte ederek token expiry davranışını deterministik test edebilir hale getirdim. Sonrasında refresh token eklerken sadece Infrastructure'daki tek sınıfa dokundum, controller değişmedi."

---

### İhlal 1.1.B — Controller'lar mapping sorumluluğu taşıyor (ve 3 kez tekrar ediyor)

**Mevcut durum**
`PostController.MapToDto`, `CommentController.MapToDto`, `CategoryController.MapToDto` — üç controller'da private mapping metodu. Ayrıca controller'lar `Blog.Domain.Entities.Post` tipini **tam nitelikli isimle** kullanıyor:

```csharp
private PostDTO MapToDto(Blog.Domain.Entities.Post post) { ... }
```

**Sorun**
- SRP: Controller'ın işi HTTP'dir, tip dönüşümü değil.
- Domain entity'leri Presentation'a kadar sızıyor. `IPostService.GetAllAsync()` `IReadOnlyList<Post>` döndürüyor — **domain modeli API sözleşmesinin parçası olmuş** durumda. `Post`'a bir alan eklediğinde API kontratı sessizce değişir.
- Duplicate Code + Shotgun Surgery: DTO'ya alan eklemek 2 dosyayı değiştirmeyi gerektirir.

**İlgili prensip/pattern**
SRP + DIP + (Adapter / Mapper)

**Refactoring adımları**
1. Servis arayüzlerinin dönüş tiplerini DTO'ya çevir: `Task<IReadOnlyList<PostResponse>> GetAllAsync(...)`.
2. Mapping'i Application katmanına taşı — projection ile (`Select`) **veritabanı seviyesinde** yap ki gereksiz kolon çekilmesin.
3. Manuel extension method mapper veya `Mapster`/`AutoMapper` kullan. Manuel mapper'ı savunabilirsen (AOT-friendly, debug edilebilir, reflection yok) mülakatta artı puandır.

**Örnek kod**

```csharp
// Blog.Application/Features/Posts/PostMappings.cs
internal static class PostMappings
{
    // IQueryable projection: SQL'e çevrilir, sadece gerekli kolonlar çekilir.
    public static IQueryable<PostResponse> ProjectToResponse(this IQueryable<Post> query) =>
        query.Select(p => new PostResponse
        {
            Id           = p.Id,
            Title        = p.Title,
            Slug         = p.Slug,
            AuthorId     = p.AuthorId,
            CategoryId   = p.CategoryId,
            CategoryName = p.Category.Name,       // JOIN, "Unknown" fallback'e gerek yok
            CommentCount = p.Comments.Count,       // COUNT(*) subquery, N+1 yok
            CreatedAt    = p.CreatedAt,
            UpdatedAt    = p.UpdatedAt
        });
}
```

**Sağladığı avantajlar**
- **B3 ve B4 hataları kökten çözülür** — `CategoryName` ve `CommentCount` artık SQL'de hesaplanır.
- Over-fetching biter: `Content` kolonu (nvarchar(max)) liste endpoint'inde çekilmez.
- Domain modeli özgürleşir; entity'yi refactor etmek API'yi kırmaz.
- Controller ~40% küçülür.

**Mülakatta nasıl anlatılır**
> "Servis katmanı domain entity döndürüyordu, mapping controller'da yapılıyordu. Bunu `IQueryable` projection'a çevirdim: mapping artık SQL'e çevriliyor, yani `CommentCount` için `COUNT(*)` subquery üretiliyor — önceden her post için ayrı sorgu atılıyor ya da hiç yüklenmediği için 0 dönüyordu. Aynı anda domain modelini API kontratından ayırmış oldum."

---

### İhlal 1.1.C — `BlogDbContext` hem persistence hem konfigürasyon sorumluluğu taşıyor

**Mevcut durum**
```csharp
public BlogDbContext() { }  // ← Bunu ekleyin

protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    if (!optionsBuilder.IsConfigured)
        optionsBuilder.UseSqlServer("Server=YOUR_SERVER;Database=BlogDb;Trusted_Connection=true;");
}
```

**Sorun**
Muhtemelen `dotnet ef migrations` komutunu çalıştırabilmek için eklenmiş. Ama sonuç: DbContext kendi bağlantısını nereden alacağını **biliyor** — bu bir Infrastructure config sorumluluğu. Yanlış connection string'e sessizce bağlanma riski var (hata vermez, `YOUR_SERVER`'a bağlanmayı dener).

**Refactoring adımları**
`OnConfiguring` ve parametresiz ctor'u sil. Design-time desteği için ayrı bir factory yaz:

```csharp
// Blog.Infrastructure/Persistence/Context/BlogDbContextFactory.cs
// Sadece `dotnet ef` komutları tarafından kullanılır, runtime'da devrede değildir.
public sealed class BlogDbContextFactory : IDesignTimeDbContextFactory<BlogDbContext>
{
    public BlogDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "..", "Blog.WebUI"))
            .AddJsonFile("appsettings.json")
            .AddUserSecrets<BlogDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseSqlServer(configuration.GetConnectionString("DefaultConnection"))
            .Options;

        return new BlogDbContext(options);
    }
}
```

**Mülakatta nasıl anlatılır**
> "Migration alabilmek için DbContext'e hardcoded connection string konulmuştu. Bunu `IDesignTimeDbContextFactory` ile çözdüm — design-time ihtiyacı runtime davranışını kirletmiyor artık, ve connection string tek kaynaktan (configuration) okunuyor."

---

## 1.2 OCP — Open/Closed Principle

### İhlal 1.2.A — Her yeni sorgu, repository arayüzünü değiştirmeyi gerektiriyor

**Mevcut durum**
```csharp
public interface IPostRepository : IRepository<Post>
{
    Task<Post?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<Post>> GetLatestPostsAsync(int count, CancellationToken ct = default);
    Task<IReadOnlyList<Post>> GetPostsByCategoryAsync(int categoryId, CancellationToken ct = default);
}
```

**Sorun**
"Yayınlanmış post'lar", "belirli yazarın post'ları", "başlıkta arama", "kategori + tarih aralığı" gibi her yeni ihtiyaç → **arayüze yeni metot** → implementasyona yeni metot → tüm mock'lara yeni metot. Arayüz sonsuza kadar büyür. Bu tam olarak "extension'a kapalı, modification'a açık" — OCP'nin tersi.

Ayrıca kombinatoryal patlama: `GetPostsByCategoryAndAuthorOrderedByDateAsync` gibi isimler kaçınılmaz hale gelir.

**İlgili prensip/pattern**
OCP + **Specification Pattern** (+ Composite, çünkü spec'ler `And`/`Or` ile birleşir)

**Refactoring adımları**
1. `Specification<T>` base sınıfını Application katmanında tanımla.
2. `SpecificationEvaluator` ile `IQueryable`'a uygula (Infrastructure'da).
3. `IRepository<T>`'ye tek bir `ListAsync(ISpecification<T> spec)` metodu ekle.
4. Özel repository metotlarını kademeli olarak spec'lere çevir.

**Örnek kod**

```csharp
// Blog.Application/Abstractions/Specifications/Specification.cs
public abstract class Specification<T>
{
    public Expression<Func<T, bool>>? Criteria { get; protected set; }
    public List<Expression<Func<T, object>>> Includes { get; } = [];
    public Expression<Func<T, object>>? OrderBy { get; private set; }
    public Expression<Func<T, object>>? OrderByDescending { get; private set; }
    public int? Take { get; private set; }
    public int? Skip { get; private set; }
    public bool AsNoTracking { get; private set; } = true;

    protected void AddInclude(Expression<Func<T, object>> include) => Includes.Add(include);
    protected void ApplyOrderByDescending(Expression<Func<T, object>> e) => OrderByDescending = e;
    protected void ApplyPaging(int skip, int take) => (Skip, Take) = (skip, take);
    protected void EnableTracking() => AsNoTracking = false;
}
```

```csharp
// Blog.Application/Features/Posts/Specifications/PublishedPostsSpec.cs
public sealed class PostsByCategorySpec : Specification<Post>
{
    public PostsByCategorySpec(int categoryId, int page, int pageSize)
    {
        Criteria = p => p.CategoryId == categoryId;
        AddInclude(p => p.Category);
        ApplyOrderByDescending(p => p.CreatedAt);
        ApplyPaging((page - 1) * pageSize, pageSize);
    }
}
```

```csharp
// Blog.Infrastructure/Persistence/Specifications/SpecificationEvaluator.cs
internal static class SpecificationEvaluator
{
    public static IQueryable<T> Apply<T>(IQueryable<T> input, Specification<T> spec) where T : BaseEntity
    {
        var query = input;

        if (spec.AsNoTracking)            query = query.AsNoTracking();
        if (spec.Criteria is not null)    query = query.Where(spec.Criteria);

        query = spec.Includes.Aggregate(query, (current, include) => current.Include(include));

        if (spec.OrderBy is not null)           query = query.OrderBy(spec.OrderBy);
        if (spec.OrderByDescending is not null) query = query.OrderByDescending(spec.OrderByDescending);

        if (spec.Skip is not null) query = query.Skip(spec.Skip.Value);
        if (spec.Take is not null) query = query.Take(spec.Take.Value);

        return query;
    }
}

// Repository<T> içine:
public async Task<IReadOnlyList<T>> ListAsync(Specification<T> spec, CancellationToken ct = default)
    => await SpecificationEvaluator.Apply(DbSet.AsQueryable(), spec).ToListAsync(ct);

public async Task<int> CountAsync(Specification<T> spec, CancellationToken ct = default)
    => await SpecificationEvaluator.Apply(DbSet.AsQueryable(), spec).CountAsync(ct);
```

**Sağladığı avantajlar**
- Yeni sorgu = **yeni sınıf**, mevcut kodda değişiklik yok. OCP'nin ders kitabı uygulaması.
- Spec'ler **bağımsız unit test edilebilir** — `Criteria.Compile()` ile in-memory listeye uygulanır, veritabanı gerekmez.
- Sayfalama, `AsNoTracking`, `Include` merkezi olarak yönetilir — şu anda hiçbiri yok.
- İş kuralı spec'leri (`ActivePostSpec`) hem sorguda hem in-memory doğrulamada kullanılabilir.

**Mülakatta nasıl anlatılır**
> "Repository arayüzleri her yeni sorguda büyüyordu — `GetLatestPostsAsync`, `GetPostsByCategoryAsync`... Bu OCP ihlaliydi ve kombinatoryal olarak patlıyordu. Specification pattern uyguladım: sorgu kriteri, include'lar, sıralama ve sayfalama bir nesnede kapsüllendi. Artık yeni sorgu eklemek yeni bir `Specification` sınıfı yazmak demek — repository'ye hiç dokunmuyorum. Ayrıca spec'leri veritabanı olmadan unit test edebiliyorum çünkü `Expression`'ı derleyip in-memory koleksiyona uygulayabiliyorum."

---

### İhlal 1.2.B — Cross-cutting concern'ler her metoda kopyalanmış

**Mevcut durum**
Her controller action'ı:
```csharp
try { ... }
catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
catch (ArgumentException ex)         { return BadRequest(new { message = ex.Message }); }
catch (Exception ex)                 { _logger.LogError(...); return StatusCode(500, ...); }
```
Her servis metodu:
```csharp
ArgumentException.ThrowIfNullOrWhiteSpace(title);
ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(categoryId, 0);
```

**Sorun**
Loglama, hata yönetimi ve validasyon **her metoda elle kopyalanmış**. Hata formatını değiştirmek → ~20 action'ı düzenlemek (Shotgun Surgery). Yeni bir cross-cutting concern (caching, retry, audit) eklemek → yine her metot.

**İlgili prensip/pattern**
OCP + **Decorator / Chain of Responsibility** (MediatR Pipeline Behavior = ikisinin birleşimi) + Middleware

**Refactoring adımları** — bkz. Bölüm 5.3 (Pipeline Behaviors) ve 5.5 (Global Exception Handling).

---

## 1.3 LSP — Liskov Substitution Principle

### İhlal 1.3.A — `Comment` entity'si `Post`/`Category` ile aynı encapsulation sözleşmesini tutmuyor

**Mevcut durum**
```csharp
public class Comment : BaseEntity
{
    public Post Post { get; set; }              // public setter
    public int PostId { get; set; }             // public setter
    public string AuthorId { get; set; } = "";  // public setter
    public string Content { get; private set; } = "";
    public void setContent(string content) => ...   // camelCase!
}
```
Karşılaştır — `Post` ve `Category`'de **tüm** setter'lar private ve invariant korumalı.

**Sorun**
`BaseEntity` alt sınıflarının hepsi "invariantları korunmuş rich domain entity" sözleşmesine uyuyor gibi görünüyor, ama `Comment` uymuyor. Bir kod parçası `BaseEntity` üzerinden çalışıyorsa `Comment`'in `PostId`'sinin dışarıdan değiştirilebileceğini bilmez. Bir yorum, ait olduğu post'tan koparılabilir:

```csharp
comment.PostId = 999;     // derlenir, hiçbir kural kontrol edilmez
comment.AuthorId = "";    // boş author, ama constructor bunu yasaklıyordu
```

Constructor'da uygulanan kural, setter ile **bypass edilebiliyor**. Bu klasik "yarım rich domain model".

Ayrıca `setContent` C# naming convention'ını ihlal ediyor (`SetContent` olmalı) — bu, arayüz tutarlılığının da kırıldığını gösteriyor.

**İlgili prensip/pattern**
LSP + Encapsulation + (Aggregate Root — bkz. 1.3.B)

**Refactoring adımları**

```csharp
public class Comment : BaseEntity
{
    private Comment() { }   // EF için

    // internal: sadece Domain assembly'si (yani Post aggregate'i) yorum yaratabilir
    internal Comment(string content, string authorId)
    {
        SetContent(content);
        SetAuthor(authorId);
    }

    public Post Post { get; private set; } = null!;
    public int PostId { get; private set; }
    public string AuthorId { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;

    public void SetContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new DomainException("Comment content cannot be empty.");
        if (content.Length > CommentRules.MaxContentLength)
            throw new DomainException($"Comment cannot exceed {CommentRules.MaxContentLength} characters.");

        Content = content.Trim();
        MarkAsUpdated();          // B2 hatasının çözümü
    }

    private void SetAuthor(string authorId)
    {
        if (string.IsNullOrWhiteSpace(authorId))
            throw new DomainException("Comment must have an author.");
        AuthorId = authorId;
    }
}
```

**Sağladığı avantajlar**
- Entity'ler tutarlı bir sözleşmeye uyar → LSP korunur.
- Geçersiz `Comment` nesnesi **hiçbir yoldan** yaratılamaz. "Make illegal states unrepresentable."
- `MarkAsUpdated()` çağrısı domain'in içinde olduğu için B2 hatası da kapanır.

---

### İhlal 1.3.B — Aggregate Root sınırı tanımlı değil

**Mevcut durum**
`Post.AddComment(comment)` var (doğru yaklaşım), ama `CommentService.CreateAsync` `Post`'u **bypass ederek** doğrudan `Comment` yaratıp `_commentRepository.AddAsync` yapıyor. Yani aynı iş için iki yol var ve biri aggregate'i atlıyor.

**Sorun**
`Post` bir aggregate root, `Comment` onun parçası. DDD kuralı: **aggregate dışından bir child entity'ye doğrudan erişilmez**. Şu anda `ICommentRepository` bu kuralı deliyor. Sonuç: post'a "yorum sayısı limiti" veya "kapalı post'a yorum yazılamaz" gibi bir kural eklemek istediğinde, iki farklı yerde uygulaman gerekir → tutarsızlık kaçınılmaz.

**Refactoring adımları**
1. `IAggregateRoot` marker interface'i tanımla; `Post` ve `Category` uygulasın.
2. `IRepository<T> where T : BaseEntity, IAggregateRoot` — **derleme zamanında** `Comment` için repository yazılmasını engelle.
3. Yorum ekleme tek yoldan: `post.AddComment(content, authorId)`.
4. Okuma tarafında (query) `ICommentReadRepository` ayrı bir arayüz olarak kalabilir — CQRS'in read tarafı aggregate kuralına tabi değildir.

**Örnek kod**

```csharp
// Blog.Domain/Common/IAggregateRoot.cs
public interface IAggregateRoot;   // marker

// Blog.Domain/Entities/Post.cs
public class Post : BaseEntity, IAggregateRoot
{
    private readonly List<Comment> _comments = [];
    public IReadOnlyCollection<Comment> Comments => _comments.AsReadOnly();

    public Comment AddComment(string content, string authorId)
    {
        if (_comments.Count >= PostRules.MaxComments)
            throw new DomainException($"A post cannot have more than {PostRules.MaxComments} comments.");

        var comment = new Comment(content, authorId);   // internal ctor
        _comments.Add(comment);
        MarkAsUpdated();

        RaiseDomainEvent(new CommentAddedDomainEvent(Id, authorId));   // bkz. 5.2
        return comment;
    }
}

// Blog.Application/Abstractions/Persistence/IRepository.cs
public interface IRepository<T> where T : BaseEntity, IAggregateRoot { ... }
//                                              ^^^^^^^^^^^^^^^^^^
// Artık ICommentRepository : IRepository<Comment> DERLENMEZ.
```

**Mülakatta nasıl anlatılır**
> "Yorum ekleme iki farklı yoldan yapılabiliyordu: `Post.AddComment` üzerinden ve `CommentRepository` üzerinden doğrudan. `Comment`, `Post` aggregate'inin bir parçası olduğu için ikincisi aggregate sınırını ihlal ediyordu. `IAggregateRoot` marker'ı ile `IRepository<T>` constraint'ini daralttım — artık `Comment` için repository yazmaya çalışırsan **derleme hatası** alıyorsun. Mimari kuralı dokümana değil, tip sistemine yazdım."

---

## 1.4 ISP — Interface Segregation Principle

### İhlal 1.4.A — `IUnitOfWork` üç repository'yi birden dayatıyor + `IAsyncDisposable` taşıyor

**Mevcut durum**
```csharp
public interface IUnitOfWork : IAsyncDisposable
{
    IPostRepository PostRepository { get; }
    ICommentRepository CommentRepository { get; }
    ICategoryRepository CategoryRepository { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
```

**Sorun**
1. Sadece `SaveChangesAsync`'e ihtiyacı olan `CategoryService`, üç repository'ye de bağımlı hale gelir. Mock yazarken üçünü de stub'lamak gerekir.
2. Her yeni entity → arayüze yeni property → **tüm mock'lar kırılır** (OCP ihlali de).
3. `IAsyncDisposable` yanlış bir ownership sinyali veriyor. `DbContext`'in yaşam döngüsü DI container'ın sorumluluğunda. Bu yüzden **B7 hatası** oluşuyor.
4. `CategoryService` hem `IUnitOfWork` hem `ICategoryRepository` alıyor — iki ayrı erişim yolu, tutarsız. `PostService` daha da beter: `_postRepository` (enjekte) ve `_unitOfWork.CategoryRepository` (UoW üzerinden) karışık kullanıyor.

**İlgili prensip/pattern**
ISP + Unit of Work'ün doğru uygulanması

**Refactoring adımları**

```csharp
// Sadece transaction sınırını temsil eder — repository barındırmaz.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IDisposable> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
```
```csharp
// Implementasyon: DbContext'i dispose ETMEZ.
internal sealed class UnitOfWork(BlogDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => context.SaveChangesAsync(ct);

    public async Task<IDisposable> BeginTransactionAsync(CancellationToken ct = default)
        => await context.Database.BeginTransactionAsync(ct);
}
```
Repository'ler doğrudan constructor'dan enjekte edilir:
```csharp
public sealed class PostService(
    IPostRepository posts,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork) : IPostService { ... }
```

> **Not:** `UnitOfWork` içindeki `new PostRepository(_context)` çağrıları da DIP ihlaliydi — UoW somut sınıfa doğrudan bağımlıydı ve DI container'ı bypass ediyordu. Bu refactor onu da çözer.

**Sağladığı avantajlar**
- **B7 hatası kapanır** (DbContext ownership).
- Her servis sadece ihtiyacı olan repository'yi alır → mock yüzeyi küçülür, test kurulumu basitleşir.
- Yeni entity eklemek `IUnitOfWork`'ü değiştirmez.
- Constructor imzası, sınıfın bağımlılıklarını **dürüstçe** gösterir (gizli bağımlılık kalmaz).

**Mülakatta nasıl anlatılır**
> "`IUnitOfWork` bir repository lokasyonu gibi kullanılıyordu ve `IAsyncDisposable` implemente ediyordu — yani DI'ın sahibi olduğu DbContext'i dispose edebiliyordu, bu potansiyel bir `ObjectDisposedException` kaynağıydı. UoW'u sadece transaction sınırını temsil edecek şekilde daralttım, repository'leri doğrudan enjekte ettim. Böylece hem ISP'yi sağladım hem de her servisin gerçek bağımlılıkları constructor'da görünür oldu."

---

### İhlal 1.4.B — `IRepository<T>` okuma ve yazmayı ayırmıyor

**Mevcut durum**
```csharp
public interface IRepository<T> {
    Task<T?> GetByIdAsync(...);   Task AddAsync(...);
    void Update(T entity);        void Delete(T entity);
    Task<IReadOnlyList<T>> GetAllAsync(...);
}
```

**Sorun**
Sadece listeleme yapan bir kod (`GetAll` endpoint'i), `Delete` ve `Update` yeteneklerini de görür. Bu hem ISP ihlali hem de güvenlik/niyet açısından zayıf. Ayrıca `GetAllAsync` **tüm tabloyu**, tracking açık, sayfalama olmadan çeker — ölçeklenebilirlik açısından tehlikeli bir API.

**Refactoring**
```csharp
public interface IReadRepository<T> where T : BaseEntity, IAggregateRoot
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> ListAsync(Specification<T> spec, CancellationToken ct = default);
    Task<int> CountAsync(Specification<T> spec, CancellationToken ct = default);
    Task<bool> AnyAsync(Specification<T> spec, CancellationToken ct = default);
}

public interface IRepository<T> : IReadRepository<T> where T : BaseEntity, IAggregateRoot
{
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
}
```
`GetAllAsync`'i tamamen kaldır — yerine `ListAsync(spec)` + zorunlu sayfalama.

---

## 1.5 DIP — Dependency Inversion Principle

### İhlal 1.5.A — Application katmanı EF Core'a bağımlı

**Mevcut durum**
`Blog.Application/Blog.Application.csproj`:
```xml
<PackageReference Include="Microsoft.EntityFrameworkCore" Version="10.0.10" />
```
`Blog.Domain/Blog.Domain.csproj`:
```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="10.0.10" />
```

**Sorun**
Clean Architecture'ın **tek en önemli kuralı**: iç katmanlar dış katmanlara ve altyapı teknolojilerine bağımlı olamaz. Domain'in EF Tools'a, Application'ın EF Core'a referansı bu kuralı doğrudan ihlal ediyor. Bir mülakatçı `csproj` dosyalarına bakar ve "Clean Architecture yapmışım" iddiasını **ilk buradan** test eder.

Bu referanslar muhtemelen kullanılmıyor bile — `Blog.Application` içindeki hiçbir dosya `Microsoft.EntityFrameworkCore` namespace'ini import etmiyor.

**Refactoring adımları**
1. Her iki `PackageReference`'ı **sil**. Derleme başarılıysa gereksizdi — muhtemelen öyle.
2. Bunu kalıcı hale getirmek için **mimari test** yaz (bkz. 3.5). Kural dokümanda kalmasın, CI'da patlasın.
3. `Directory.Packages.props` ile central package management'a geç.

**Örnek kod — mimari testi**

```csharp
// Blog.UnitTests/Architecture/LayerDependencyTests.cs
// NuGet: NetArchTest.Rules
public class LayerDependencyTests
{
    private static readonly Assembly Domain      = typeof(Post).Assembly;
    private static readonly Assembly Application = typeof(IPostService).Assembly;

    [Fact]
    public void Domain_Should_Not_Depend_On_Any_Other_Layer()
    {
        var result = Types.InAssembly(Domain)
            .ShouldNot()
            .HaveDependencyOnAny("Blog.Application", "Blog.Infrastructure",
                                 "Blog.WebUI", "Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Domain katmanı sızıntı yapıyor: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Application_Should_Not_Depend_On_Infrastructure_Or_EfCore()
    {
        var result = Types.InAssembly(Application)
            .ShouldNot()
            .HaveDependencyOnAny("Blog.Infrastructure", "Blog.WebUI", "Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Application katmanı sızıntı yapıyor: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
```

**Sağladığı avantajlar**
- Mimari kural **otomatik olarak korunur**. 6 ay sonra biri yanlışlıkla `using Microsoft.EntityFrameworkCore;` yazarsa CI kırmızıya döner.
- Mülakatta "Clean Architecture yaptım" demek yerine **"Clean Architecture'ı test ettim"** diyebilirsin. Bu ciddi bir seviye farkıdır.

**Mülakatta nasıl anlatılır**
> "Katman kurallarının zamanla erozyona uğradığını gördüm — Application, EF Core'a referans veriyordu. Bunu sadece temizlemekle kalmadım, `NetArchTest` ile mimari testler yazdım. Artık katman ihlali bir code review konusu değil, bir CI failure. Mimari kararı çalıştırılabilir hale getirmiş oldum."

---

### İhlal 1.5.B — Presentation katmanı Infrastructure'a doğrudan bağımlı

**Mevcut durum**
```csharp
// Blog.WebUI/Controllers/AuthController.cs
using Blog.Infrastructure.Identity;
private readonly UserManager<ApplicationUser> _userManager;
...
await _userManager.AddToRoleAsync(user, Roles.Member);
```
Ayrıca `Blog.WebUI.csproj` → `Blog.Infrastructure.csproj` project reference'ı var.

**Sorun**
Presentation, Infrastructure'ın somut tiplerini (`ApplicationUser`, `UserManager<>`, `Roles`) doğrudan kullanıyor. Kimlik sağlayıcısını değiştirmek (Identity → Auth0/Keycloak) controller'ı yeniden yazmayı gerektirir.

`Roles` sınıfı da yanlış katmanda: rol isimleri bir **domain kavramıdır**, Identity implementasyon detayı değil. Ayrıca `class` olarak tanımlanmış (`static class` olmalı) ve controller'larda `[Authorize(Roles = "Admin")]` şeklinde **magic string** olarak kullanılıyor — `Roles.Admin` sabiti varken.

**Refactoring adımları**
1. `Roles`'u `Blog.Domain/Constants/Roles.cs`'e taşı, `static class` yap.
2. `[Authorize(Roles = Roles.Admin)]` kullan (const olduğu için attribute'ta çalışır).
3. `IIdentityService` soyutlamasını Application'da tanımla, Infrastructure'da uygula.
4. `Blog.WebUI` → `Blog.Infrastructure` project reference'ını **kaldır**; DI kaydı için Composition Root'ta bir `AddInfrastructure()` extension'ı yeterli olacak şekilde `InternalsVisibleTo` veya ayrı bir bootstrapper projesi kullan.

> **Pragmatik not:** Composition Root'un (Program.cs) Infrastructure'ı tanıması normaldir ve kabul edilebilir. Asıl sorun **controller'ların** tanıması. Minimum hedef: hiçbir controller `Blog.Infrastructure` namespace'ini import etmesin.

**Örnek kod**

```csharp
// Blog.Application/Abstractions/Identity/IIdentityService.cs
public interface IIdentityService
{
    Task<Result<AuthenticatedUser>> ValidateCredentialsAsync(string email, string password, CancellationToken ct);
    Task<Result<string>> RegisterAsync(RegisterUserCommand command, CancellationToken ct);
    Task<IReadOnlyList<string>> GetRolesAsync(string userId, CancellationToken ct);
}

public sealed record AuthenticatedUser(string Id, string Email, string UserName, IReadOnlyList<string> Roles);
```

---

# 2. Design Pattern Analizi

## 2.1 Mevcut Pattern'ler

| Pattern | Durum | Değerlendirme |
|---------|-------|---------------|
| **Repository** | ✅ Var | Uygulanmış ama Specification olmadığı için OCP ihlali üretiyor. `Comment` için repository olması aggregate sınırını deliyor. `IQueryable` sızdırmaması iyi. |
| **Unit of Work** | ⚠️ Yanlış | Repository lokasyonu olarak kullanılmış; `IAsyncDisposable` ownership hatası (B7); içinde `new` ile somut repository yaratıyor (DIP). |
| **Layered / Clean Architecture** | ⚠️ Yarım | Katmanlar var, bağımlılık yönü kısmen ihlal (1.5.A, 1.5.B). |
| **Strategy** | ✅ Örtük | `IEntityTypeConfiguration<T>` implementasyonları — EF'in Strategy kullanımı. Kendi kodunda bilinçli Strategy yok. |
| **Template Method** | ✅ Örtük | `Repository<T>` base + türetilmiş repository'ler. Zayıf bir örnek (hook method yok). |
| **Factory Method** | ✅ Örtük | Entity constructor'ları invariant koruyor. Gerçek Factory değil ama doğru yönde. |
| **Domain Model (rich)** | ⚠️ Yarım | `Post`/`Category` doğru, `Comment` değil (1.3.A). Value Object hiç yok. |

## 2.2 Eksik / Uygulanmalı Pattern'ler

### 2.2.1 Result Pattern — **En Yüksek Öncelik**

**Mevcut durum**
```csharp
public async Task<bool> UpdateAsync(...)   // false = ne demek?
{
    var post = await _postRepository.GetByIdAsync(id, ct);
    if (post is null) return false;                                    // "bulunamadı"

    if (category is null)
        throw new InvalidOperationException($"Category with ID {categoryId} not found.");  // yine "bulunamadı", ama exception

    if (existingPost is not null)
        throw new InvalidOperationException($"A post with slug '{slug}' already exists.");  // "çakışma"
    ...
}
```

**Sorun**
1. **Exception'lar akış kontrolü için kullanılıyor.** "Slug zaten var" beklenen bir iş kuralı sonucudur, istisnai bir durum değil. Exception fırlatmak hem pahalıdır (stack unwinding) hem de niyeti gizler.
2. **Dönüş tipi iletişim kurmuyor.** `bool` — `false` ne demek? Bulunamadı mı, izin yok mu, çakışma mı? Controller ayırt edemiyor, bu yüzden hepsine `404` dönüyor.
3. **Aynı anlam iki farklı mekanizmayla** taşınıyor: "bulunamadı" bazen `false`, bazen `InvalidOperationException`. Tutarsız.
4. Metot imzasına bakarak hangi hataların olabileceğini **göremezsin** — exception'lar C#'ta imzada görünmez.
5. `DeleteAllByPostIdAsync` yorum yoksa `false` dönüyor — bu bir hata değil, başarılı bir no-op. Semantik bozuk.

**İlgili pattern**
Result Pattern (Railway Oriented Programming) — Functional error handling

**Refactoring adımları**
1. `Result` / `Result<T>` ve `Error` tiplerini `Blog.Domain/Common`'a ekle.
2. Hata kodlarını statik olarak tanımla (`PostErrors.SlugAlreadyExists`).
3. Servis imzalarını `Task<Result<T>>` yap.
4. Controller'da tek bir `ToActionResult()` extension'ı ile HTTP'ye çevir.

**Örnek kod**

```csharp
// Blog.Domain/Common/Result.cs
public enum ErrorType { None, Validation, NotFound, Conflict, Forbidden, Unexpected }

public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.None);

    public static Error NotFound(string code, string msg)   => new(code, msg, ErrorType.NotFound);
    public static Error Conflict(string code, string msg)   => new(code, msg, ErrorType.Conflict);
    public static Error Validation(string code, string msg) => new(code, msg, ErrorType.Validation);
}

public class Result
{
    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None)  throw new InvalidOperationException("Başarılı sonuç hata taşıyamaz.");
        if (!isSuccess && error == Error.None) throw new InvalidOperationException("Başarısız sonuç hata taşımalı.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    public static Result Success()               => new(true, Error.None);
    public static Result Failure(Error error)    => new(false, error);
    public static Result<T> Success<T>(T value)  => new(value, true, Error.None);
    public static Result<T> Failure<T>(Error e)  => new(default, false, e);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, bool isSuccess, Error error) : base(isSuccess, error) => _value = value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Başarısız sonucun değeri okunamaz.");

    // Implicit conversion: `return post;` yazabilmek için
    public static implicit operator Result<T>(T value) => Success(value);
}
```

```csharp
// Blog.Application/Features/Posts/PostErrors.cs
public static class PostErrors
{
    public static Error NotFound(int id) =>
        Error.NotFound("Post.NotFound", $"{id} numaralı gönderi bulunamadı.");

    public static Error SlugAlreadyExists(string slug) =>
        Error.Conflict("Post.SlugConflict", $"'{slug}' slug'ı zaten kullanılıyor.");

    public static Error CategoryNotFound(int categoryId) =>
        Error.NotFound("Post.CategoryNotFound", $"{categoryId} numaralı kategori bulunamadı.");
}
```

```csharp
// Servis — exception yok, akış lineer
public async Task<Result> UpdateAsync(UpdatePostCommand command, CancellationToken ct)
{
    var post = await _posts.GetByIdAsync(command.Id, ct);
    if (post is null)
        return Result.Failure(PostErrors.NotFound(command.Id));

    if (!await _categories.AnyAsync(new CategoryByIdSpec(command.CategoryId), ct))
        return Result.Failure(PostErrors.CategoryNotFound(command.CategoryId));

    if (post.Slug.Value != command.Slug &&
        await _posts.AnyAsync(new PostBySlugSpec(command.Slug), ct))
        return Result.Failure(PostErrors.SlugAlreadyExists(command.Slug));

    post.Update(command.Title, command.Content, Slug.Create(command.Slug), command.CategoryId);

    await _unitOfWork.SaveChangesAsync(ct);
    return Result.Success();
}
```

```csharp
// Blog.WebUI/Extensions/ResultExtensions.cs — TEK yerde HTTP eşlemesi
public static class ResultExtensions
{
    public static IActionResult ToActionResult(this Result result) =>
        result.IsSuccess
            ? new NoContentResult()
            : Problem(result.Error);

    public static IActionResult ToActionResult<T>(this Result<T> result) =>
        result.IsSuccess
            ? new OkObjectResult(result.Value)
            : Problem(result.Error);

    private static ObjectResult Problem(Error error)
    {
        var status = error.Type switch
        {
            ErrorType.NotFound   => StatusCodes.Status404NotFound,
            ErrorType.Conflict   => StatusCodes.Status409Conflict,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Forbidden  => StatusCodes.Status403Forbidden,
            _                    => StatusCodes.Status500InternalServerError
        };

        return new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title  = error.Code,
            Detail = error.Message,
            Type   = $"https://blogproje.dev/errors/{error.Code}"
        }) { StatusCode = status };
    }
}
```

```csharp
// Controller: 45 satırdan 4 satıra
[HttpPut("{id:int}")]
public async Task<IActionResult> Update(int id, UpdatePostRequest request, CancellationToken ct)
    => (await _postService.UpdateAsync(request.ToCommand(id), ct)).ToActionResult();
```

**Sağladığı avantajlar**
- Hata durumları **imzada görünür**: `Task<Result>` okunduğunda başarısızlığın mümkün olduğu bellidir.
- HTTP status kodu eşlemesi **tek bir yerde**. `409 Conflict` gibi doğru kodlar dönmeye başlar (şu an her şey 400/404).
- Exception maliyeti ortadan kalkar (beklenen senaryolarda).
- Controller'lardaki ~60 satır `try/catch` silinir.
- `ProblemDetails` (RFC 7807) ile standart API hata formatı.

**Mülakatta nasıl anlatılır**
> "Servisler iş kuralı ihlallerini `InvalidOperationException` ile bildiriyordu ve controller bunları yakalayıp 400'e çeviriyordu. 'Slug zaten var' beklenen bir sonuçtur — istisnai değil. Result pattern uyguladım: hatayı tipe kodladım, `ErrorType` enum'ı ile HTTP eşlemesini tek bir extension'da topladım. Şimdi `409 Conflict` gibi semantik olarak doğru kodlar dönüyor, controller'lardan ~60 satır try/catch silindi ve — en önemlisi — metot imzasına bakarak hangi hataların mümkün olduğunu görebiliyorum. Exception'ları gerçekten istisnai durumlara sakladım."

---

### 2.2.2 CQRS + Mediator — Servis Katmanının Varlık Sebebi

**Mevcut durum**
```csharp
public async Task<Post?> GetByIdAsync(int id, CancellationToken ct = default)
{
    ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(id, 0);
    return await _postRepository.GetByIdAsync(id, ct);   // sadece delege ediyor
}
```
`PostService`'in 9 metodundan 5'i saf pass-through. `CategoryService`'in 8'inden 5'i.

**Sorun**
Bu klasik **Middle Man** code smell'i. Servis katmanı bir guard clause dışında değer üretmiyor ama:
- Her yeni endpoint 3 yerde değişiklik gerektiriyor: interface + implementation + controller.
- `IPostService` 9 metotlu bir "God Interface"e doğru büyüyor (ISP).
- Cross-cutting concern eklenecek yer yok.

Ayrıca **okuma ve yazma aynı modeli paylaşıyor**: `GetAllAsync` yazma için tasarlanmış rich entity'yi döndürüyor, tracking açık, tüm kolonlar çekiliyor.

**İlgili pattern**
**CQRS** (Command Query Responsibility Segregation) + **Mediator** (MediatR)

**Refactoring adımları**
1. `MediatR` paketini `Blog.Application`'a ekle.
2. Feature-based klasör yapısına geç (teknik katman yerine iş yeteneği bazlı).
3. Her use-case bir `Command`/`Query` + `Handler` olsun.
4. Controller `ISender` alsın, servis arayüzleri kalksın.
5. Read tarafında entity yerine **doğrudan DTO projection** kullan.

**Örnek klasör yapısı**
```
Blog.Application/
├── Common/
│   ├── Behaviors/          → ValidationBehavior, LoggingBehavior, CachingBehavior...
│   └── Interfaces/
└── Features/
    └── Posts/
        ├── Commands/
        │   ├── CreatePost/
        │   │   ├── CreatePostCommand.cs
        │   │   ├── CreatePostCommandHandler.cs
        │   │   └── CreatePostCommandValidator.cs
        │   ├── UpdatePost/
        │   └── DeletePost/
        ├── Queries/
        │   ├── GetPostBySlug/
        │   └── GetPostsPaged/
        └── PostErrors.cs
```

**Örnek kod**

```csharp
// Features/Posts/Commands/CreatePost/CreatePostCommand.cs
public sealed record CreatePostCommand(
    string Title,
    string Content,
    string Slug,
    int CategoryId) : IRequest<Result<int>>;
```

```csharp
// Features/Posts/Commands/CreatePost/CreatePostCommandHandler.cs
internal sealed class CreatePostCommandHandler(
    IPostRepository posts,
    ICategoryRepository categories,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePostCommand, Result<int>>
{
    public async Task<Result<int>> Handle(CreatePostCommand command, CancellationToken ct)
    {
        // Not: Null/boş kontrolleri artık ValidationBehavior'da — burada sadece İŞ KURALI var.
        if (!await categories.AnyAsync(new CategoryByIdSpec(command.CategoryId), ct))
            return Result.Failure<int>(PostErrors.CategoryNotFound(command.CategoryId));

        var slugResult = Slug.Create(command.Slug);
        if (slugResult.IsFailure)
            return Result.Failure<int>(slugResult.Error);

        if (await posts.AnyAsync(new PostBySlugSpec(slugResult.Value), ct))
            return Result.Failure<int>(PostErrors.SlugAlreadyExists(command.Slug));

        var post = Post.Create(command.Title, command.Content, slugResult.Value,
                               currentUser.UserId, command.CategoryId);

        await posts.AddAsync(post, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return post.Id;   // implicit conversion → Result<int>
    }
}
```

```csharp
// Features/Posts/Queries/GetPostsPaged/GetPostsPagedQueryHandler.cs
// Read tarafı: entity'ye hiç uğramaz, doğrudan DTO'ya projekte eder.
internal sealed class GetPostsPagedQueryHandler(IBlogReadDbContext db)
    : IRequestHandler<GetPostsPagedQuery, Result<PagedResult<PostListItem>>>
{
    public async Task<Result<PagedResult<PostListItem>>> Handle(GetPostsPagedQuery q, CancellationToken ct)
    {
        var query = db.Posts.AsNoTracking();

        if (q.CategoryId is not null)
            query = query.Where(p => p.CategoryId == q.CategoryId);

        if (!string.IsNullOrWhiteSpace(q.Search))
            query = query.Where(p => EF.Functions.Like(p.Title, $"%{q.Search}%"));

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(p => new PostListItem(
                p.Id, p.Title, p.Slug, p.Category.Name, p.Comments.Count, p.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<PostListItem>(items, total, q.Page, q.PageSize);
    }
}
```

```csharp
// Controller
[ApiController]
[Route("api/v{version:apiVersion}/posts")]
public sealed class PostsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPaged([FromQuery] GetPostsPagedQuery query, CancellationToken ct)
        => (await sender.Send(query, ct)).ToActionResult();

    [HttpPost, Authorize(Roles = Roles.Author)]
    public async Task<IActionResult> Create(CreatePostCommand command, CancellationToken ct)
        => (await sender.Send(command, ct)).ToActionResult();
}
```

**Sağladığı avantajlar**
- **Middle Man smell'i ortadan kalkar** — her handler tek bir use-case'i temsil eder, gerçek iş yapar.
- **SRP mükemmel şekilde sağlanır**: bir handler'ın değişme sebebi tam olarak bir tanedir.
- **Pipeline Behavior'lara kapı açılır** — validation, logging, caching, transaction, retry hepsi tek satır kayıtla tüm handler'lara uygulanır (Decorator/CoR).
- Okuma tarafı yazma modelinden bağımsız optimize edilir: sayfalama, projection, `AsNoTracking`.
- Yeni feature = **yeni klasör**, mevcut hiçbir dosyaya dokunulmaz (OCP).
- Test: handler'ları controller olmadan doğrudan test edersin.

**Mülakatta nasıl anlatılır**
> "Servis katmanı çoğunlukla repository'ye pass-through yapıyordu — klasik Middle Man smell'i. CQRS'e geçtim: her use-case bir Command/Query ve handler'ı oldu. Bunun asıl kazancı sadece organizasyon değildi — Mediator pipeline'ı sayesinde validation, logging, caching ve transaction yönetimini **her handler'a tek satırla** uygulayabildim. Önceden bunların her biri her metoda elle kopyalanacaktı. Okuma tarafını da ayırdım: query handler'lar entity'ye hiç uğramadan doğrudan DTO'ya projekte ediyor, böylece liste endpoint'inde `nvarchar(max)` içerik kolonu çekilmiyor."

---

### 2.2.3 Value Object — Primitive Obsession'ın Çözümü

**Mevcut durum**
```csharp
Task<int> CreateAsync(string title, string content, string slug, string authorId, int categoryId, CancellationToken ct);
```

**Sorun**
Peş peşe 4 `string` parametresi. Şunu yazarsan:
```csharp
await _postService.CreateAsync(content, title, slug, authorId, categoryId);  // title/content yer değişti
```
**derlenir, çalışır, veritabanına yanlış veri yazar.** Tip sistemi seni korumuyor.

Daha derini: `Slug` bir domain kavramıdır — kuralları var (küçük harf, boşluk yok, sadece `a-z0-9-`, max 250 karakter, unique). Şu anda:
- Slug kuralları **hiçbir yerde uygulanmıyor** — `SetSlug` sadece boş mu diye bakıyor.
- Client `"Bu Bir Başlık!!!"` gönderirse aynen kaydedilir, URL'de bozuk görünür.
- Slug üretme mantığı **yok** — kullanıcıdan isteniyor, oysa başlıktan türetilmeli.

**İlgili pattern**
Value Object (DDD) + Parameter Object

**Refactoring adımları**

```csharp
// Blog.Domain/ValueObjects/Slug.cs
public sealed partial record Slug
{
    public const int MaxLength = 250;

    private Slug(string value) => Value = value;

    public string Value { get; }

    public static Result<Slug> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Result.Failure<Slug>(Error.Validation("Slug.Empty", "Slug boş olamaz."));

        var normalized = input.Trim().ToLowerInvariant();

        if (normalized.Length > MaxLength)
            return Result.Failure<Slug>(
                Error.Validation("Slug.TooLong", $"Slug en fazla {MaxLength} karakter olabilir."));

        if (!SlugPattern().IsMatch(normalized))
            return Result.Failure<Slug>(
                Error.Validation("Slug.InvalidFormat",
                    "Slug yalnızca küçük harf, rakam ve tire içerebilir."));

        return new Slug(normalized);
    }

    /// <summary>Başlıktan otomatik slug üretir. Türkçe karakterleri transliterate eder.</summary>
    public static Slug FromTitle(string title)
    {
        var s = title.Trim().ToLowerInvariant();

        foreach (var (from, to) in TurkishMap)
            s = s.Replace(from, to);

        s = NonAlphanumeric().Replace(s, "-");
        s = MultipleDashes().Replace(s, "-").Trim('-');

        return new Slug(s.Length > MaxLength ? s[..MaxLength].TrimEnd('-') : s);
    }

    private static readonly (string From, string To)[] TurkishMap =
        [("ı","i"), ("ğ","g"), ("ü","u"), ("ş","s"), ("ö","o"), ("ç","c")];

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")] private static partial Regex SlugPattern();
    [GeneratedRegex(@"[^a-z0-9]+")]                 private static partial Regex NonAlphanumeric();
    [GeneratedRegex(@"-{2,}")]                      private static partial Regex MultipleDashes();

    public override string ToString() => Value;
}
```

```csharp
// EF Core eşlemesi — ValueObject veritabanında düz string olarak durur
// Blog.Infrastructure/Persistence/Configurations/PostConfiguration.cs
builder.Property(x => x.Slug)
    .HasConversion(slug => slug.Value, value => Slug.Create(value).Value)
    .IsRequired()
    .HasMaxLength(Slug.MaxLength);

builder.HasIndex(x => x.Slug).IsUnique();
```

`record` olduğu için **yapısal eşitlik** bedava gelir:
```csharp
Slug.FromTitle("Merhaba Dünya") == Slug.FromTitle("merhaba  dünya")   // true
```

**Sağladığı avantajlar**
- Geçersiz slug **sisteme hiç giremez** — validasyon tek bir yerde, tipin içinde.
- Parametre karışması derleme hatası verir: `Slug` `string` yerine geçmez.
- Slug üretme mantığı domain'e ait olduğu yere yerleşir; her çağıranın yeniden yazması gerekmez.
- Türkçe karakter dönüşümü gibi kural **test edilebilir bir birim** haline gelir.
- Aynı desen `Email`, `Title`, `Money`, `DateRange` için tekrarlanabilir.

**Mülakatta nasıl anlatılır**
> "Metot imzalarında peş peşe 4 string parametresi vardı — title ve content'i yer değiştirsen derleyici uyarmıyordu. Daha önemlisi, slug bir domain kavramıydı ama sadece 'boş mu' diye kontrol ediliyordu; format kuralı hiçbir yerde yoktu. `Slug` value object'i yazdım: `Create` factory'si `Result<Slug>` döndürüyor, `FromTitle` Türkçe karakterleri transliterate ederek başlıktan üretiyor. EF Core `HasConversion` ile veritabanında hâlâ düz string. Sonuç: geçersiz bir slug'ın var olması artık **tip düzeyinde imkânsız** — 'make illegal states unrepresentable' prensibi."

---

### 2.2.4 Domain Events + Observer

**Mevcut durum**
Yok. Bir post yayınlandığında yan etkiler (cache invalidation, bildirim, arama indeksi, istatistik) uygulanacak bir yer yok — hepsi handler'ın içine gömülmek zorunda kalır.

**Sorun**
"Post oluşturulduğunda: cache temizle + abonelere mail gönder + Elasticsearch'e indeksle + yazar istatistiğini güncelle" gereksinimi geldiğinde `CreatePostCommandHandler` 4 bağımlılık daha alır ve 4 sorumluluk daha yüklenir. SRP çöker, handler test edilemez hale gelir, mail servisi çöktüğünde post oluşturulamaz.

**İlgili pattern**
**Observer** + Domain Events (+ Mediator dağıtım için)

**Örnek kod**

```csharp
// Blog.Domain/Common/IDomainEvent.cs
public interface IDomainEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredOnUtc { get; }
}

public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
    public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;
}
```

```csharp
// Blog.Domain/Common/BaseEntity.cs
public abstract class BaseEntity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public int Id { get; protected set; }
    public DateTime CreatedAt { get; protected set; }
    public DateTime? UpdatedAt { get; protected set; }
    public bool IsDeleted { get; private set; }

    [NotMapped]
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
    ...
}
```

```csharp
// Blog.Domain/Events/PostPublishedDomainEvent.cs
public sealed record PostPublishedDomainEvent(int PostId, string Slug, int CategoryId, string AuthorId)
    : DomainEvent;
```

```csharp
// Post.Create içinde:
public static Post Create(string title, string content, Slug slug, string authorId, int categoryId)
{
    var post = new Post { ... };
    post.RaiseDomainEvent(new PostPublishedDomainEvent(post.Id, slug.Value, categoryId, authorId));
    return post;
}
```

```csharp
// Blog.Infrastructure/Persistence/Interceptors/DomainEventDispatchInterceptor.cs
// SaveChanges'ten SONRA dispatch → event'ler sadece commit başarılıysa yayılır
public sealed class DomainEventDispatchInterceptor(IPublisher publisher) : SaveChangesInterceptor
{
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        var context = eventData.Context;
        if (context is null) return result;

        var entitiesWithEvents = context.ChangeTracker
            .Entries<BaseEntity>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count != 0)
            .ToList();

        var events = entitiesWithEvents.SelectMany(e => e.DomainEvents).ToList();
        entitiesWithEvents.ForEach(e => e.ClearDomainEvents());

        foreach (var domainEvent in events)
            await publisher.Publish(domainEvent, ct);

        return result;
    }
}
```

```csharp
// Handler'lar — her biri BAĞIMSIZ, her biri TEK sorumluluk
internal sealed class InvalidateCacheOnPostPublished(ICacheService cache)
    : INotificationHandler<PostPublishedDomainEvent>
{
    public Task Handle(PostPublishedDomainEvent e, CancellationToken ct)
        => cache.RemoveByPrefixAsync("posts:", ct);
}

internal sealed class NotifySubscribersOnPostPublished(IEmailService email, ISubscriberRepository subs)
    : INotificationHandler<PostPublishedDomainEvent>
{
    public async Task Handle(PostPublishedDomainEvent e, CancellationToken ct) { ... }
}
```

**Sağladığı avantajlar**
- Yeni yan etki = **yeni sınıf**. `CreatePostCommandHandler`'a hiç dokunulmaz (OCP).
- Handler bağımlılıkları azalır, testi basitleşir.
- İş kuralı (post yayınlandı) yan etkilerinden **ayrışır** — domain saf kalır.
- `SavedChangesAsync` kullanımı sayesinde event'ler yalnızca transaction başarılıysa yayılır.

**Mülakatta nasıl anlatılır**
> "Yan etkiler için bir yer yoktu — cache invalidation, bildirim, indeksleme hepsi handler'ın içine girecekti. Domain Events ekledim: entity kendi olayını üretiyor, EF `SaveChangesInterceptor`'ı **commit sonrası** MediatR ile publish ediyor. Kritik detay şu: `SavingChanges` yerine `SavedChanges` kullandım, çünkü commit başarısız olursa event yayılmamalı. Artık yeni bir yan etki eklemek yeni bir `INotificationHandler` yazmak demek — mevcut handler'a dokunmuyorum. Bu Observer pattern'in domain seviyesinde uygulanması."

---

### 2.2.5 Chain of Responsibility / Decorator — Pipeline Behaviors

Bkz. Bölüm 5.3. MediatR `IPipelineBehavior` tam olarak bu iki pattern'in birleşimidir ve mülakatta böyle anlatılması güçlü bir sinyaldir.

---

### 2.2.6 Strategy — Uygulanabilecek Yerler

| Yer | Strateji | Fayda |
|-----|----------|-------|
| Slug üretimi | `ISlugStrategy`: `TitleBased`, `TitleWithDateSuffix`, `IdBased` | Çakışma politikası değiştirilebilir olur |
| Sıralama | `IPostSortStrategy`: `Newest`, `MostCommented`, `Alphabetical` | `?sort=` parametresi if-else zinciri olmaz |
| Cache | `ICacheService`: `InMemory` / `Redis` / `NoOp` | Ortama göre DI'da değişir, kod aynı kalır |
| Bildirim | `INotificationChannel`: `Email`, `Push`, `Webhook` | Yeni kanal = yeni sınıf |

**Örnek — Strategy + Factory birlikte:**

```csharp
public interface IPostSortStrategy
{
    string Key { get; }
    IQueryable<Post> Apply(IQueryable<Post> query);
}

internal sealed class NewestFirstStrategy : IPostSortStrategy
{
    public string Key => "newest";
    public IQueryable<Post> Apply(IQueryable<Post> q) => q.OrderByDescending(p => p.CreatedAt);
}

internal sealed class MostCommentedStrategy : IPostSortStrategy
{
    public string Key => "most-commented";
    public IQueryable<Post> Apply(IQueryable<Post> q) => q.OrderByDescending(p => p.Comments.Count);
}

// Factory — switch/if-else YOK
internal sealed class PostSortStrategyFactory(IEnumerable<IPostSortStrategy> strategies)
{
    private readonly Dictionary<string, IPostSortStrategy> _map =
        strategies.ToDictionary(s => s.Key, StringComparer.OrdinalIgnoreCase);

    public IPostSortStrategy Resolve(string? key) =>
        key is not null && _map.TryGetValue(key, out var s) ? s : _map["newest"];
}

// DI: services.Scan(...).AddClasses(c => c.AssignableTo<IPostSortStrategy>()).AsImplementedInterfaces();
// Yeni sıralama eklemek = yeni sınıf. Factory'ye dokunmuyorsun. Saf OCP.
```

---

### 2.2.7 Diğer Pattern'ler — Nerede Uygulanır

| Pattern | Uygulanacak Yer | Öncelik |
|---------|-----------------|---------|
| **Builder** | Test veri kurulumu: `PostBuilder.New().WithTitle("x").WithComments(3).Build()`. Ayrıca `Specification` zaten fluent builder mantığında. | Orta |
| **Facade** | `IIdentityService` — `UserManager` + `SignInManager` + `RoleManager` + `IJwtTokenGenerator`'ı tek bir sade arayüz arkasına alır. | Yüksek |
| **Adapter** | `ICacheService` → `IDistributedCache` adaptörü; `IEmailService` → SendGrid adaptörü. Üçüncü parti API'yi domain diline çevirir. | Orta |
| **Decorator** | `CachedPostRepository : IPostRepository` — repository'yi sararak cache ekler, orijinal sınıf değişmez. Scrutor'un `.Decorate<>()` metodu ile tek satır. | Yüksek |
| **Command** | CQRS command'ları zaten bu. Ayrıca `IUnitOfWork.BeginTransaction` + command queue. | Yüksek |
| **State** | `Post.Status`: `Draft → InReview → Published → Archived`. Şu anda hiç durum yok. Geçiş kurallarını (`Archived`'dan `Draft`'a dönülemez) State pattern ile modelle. | Orta |
| **Template Method** | `Specification<T>` base + türetilenler; ayrıca `IntegrationTestBase` (setup/teardown iskeleti). | Düşük |
| **Abstract Factory** | Çoklu veritabanı desteği (SqlServer/PostgreSQL) gerekirse. Bu proje için **over-engineering** — önerilmez, ama mülakatta "neden kullanmadım" diye anlatılabilir olması değerli. | Düşük |

---

# 3. Mimari İyileştirmeler

## 3.1 Clean Architecture Eksikleri

| Kural | Durum | Açıklama |
|-------|-------|----------|
| Domain hiçbir şeye bağımlı olmamalı | ❌ | `Blog.Domain.csproj` → `Microsoft.EntityFrameworkCore.Tools` |
| Application yalnızca Domain'e bağımlı olmalı | ❌ | `Blog.Application.csproj` → `Microsoft.EntityFrameworkCore` |
| Infrastructure Application'ı implemente etmeli | ✅ | Doğru yön |
| Presentation Infrastructure'ı tanımamalı | ❌ | `AuthController` → `Blog.Infrastructure.Identity` |
| Composition Root tek yerde olmalı | ⚠️ | `AddInfrastructure` içinde **Application servisleri** de kayıtlı. `AddApplication()` ayrı olmalı. |
| Domain'de altyapı tipi olmamalı | ✅ | Temiz |
| Katman kuralları test edilmeli | ❌ | Mimari test yok |
| Use-case'ler açıkça modellenmiş olmalı | ❌ | Servis metotları use-case değil, CRUD |

### Önerilen hedef yapı

```
src/
├── Blog.Domain/            → Entity, ValueObject, DomainEvent, DomainException, IAggregateRoot
│                             SIFIR NuGet bağımlılığı
├── Blog.Application/       → Command/Query + Handler, Behavior, Specification, Abstraction, DTO
│                             Bağımlılık: Domain + MediatR + FluentValidation
├── Blog.Infrastructure/    → EF Core, Identity, JWT, Cache, Email, Interceptor, Outbox
│                             Bağımlılık: Application + Domain
└── Blog.WebUI/             → Controller, Middleware, Filter, Program.cs (Composition Root)
                              Bağımlılık: Application (+ Composition Root için Infrastructure)
tests/
├── Blog.UnitTests/         → Domain + Handler + Specification + Architecture testleri (xUnit)
├── Blog.IntegrationTests/  → WebApplicationFactory + Testcontainers (xUnit — NUnit'ten çevir)
└── Blog.ArchitectureTests/ → NetArchTest (ayrı proje olarak da tutulabilir)
```

## 3.2 Composition Root Ayrımı

**Mevcut durum:** `ServiceRegistration.AddInfrastructure()` hem DbContext hem repository hem **Application servislerini** (`IPostService`, `ICommentService`, `ICategoryService`) hem Identity'yi kaydediyor.

**Sorun:** Infrastructure, Application'ın iç yapısını biliyor. Application katmanı kendi bağımlılıklarını kaydedemiyor.

**Refactoring:**

```csharp
// Blog.Application/DependencyInjection.cs
public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(ApplicationServiceRegistration).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            // Sıra ÖNEMLİ: dıştan içe doğru çalışır.
            cfg.AddOpenBehavior(typeof(RequestLoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(CachingBehavior<,>));
            cfg.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        return services;
    }
}
```

```csharp
// Blog.Infrastructure/DependencyInjection.cs — sadece altyapı
public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
{
    services.AddOptions<JwtOptions>()
        .Bind(config.GetSection(JwtOptions.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();                       // Eksik config → uygulama AÇILMAZ

    services.AddSingleton(TimeProvider.System);

    services.AddScoped<AuditableEntityInterceptor>();
    services.AddScoped<DomainEventDispatchInterceptor>();

    services.AddDbContext<BlogDbContext>((sp, options) =>
        options.UseSqlServer(
                config.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("DefaultConnection tanımlı değil."),
                sql => sql.EnableRetryOnFailure(          // Transient hata dayanıklılığı
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null))
               .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>(),
                                sp.GetRequiredService<DomainEventDispatchInterceptor>()));

    services.AddScoped<IPostRepository, PostRepository>();
    services.AddScoped<ICategoryRepository, CategoryRepository>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();

    services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
    services.AddScoped<IIdentityService, IdentityService>();
    services.AddScoped<ICurrentUserService, CurrentUserService>();

    // Decorator (Scrutor) — cache'i repository'nin ÜSTÜNE sarar
    services.Decorate<IPostRepository, CachedPostRepository>();

    return services;
}
```

```csharp
// Program.cs
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddWebApi(builder.Configuration);
```

## 3.3 Dependency Injection Değerlendirmesi

**İyi olanlar:**
- Constructor injection tutarlı kullanılmış, service locator anti-pattern'i yok.
- Lifetime'lar doğru (`Scoped`).
- Extension method ile modüler kayıt (`AddInfrastructure`).

**Sorunlar:**

| Sorun | Konum | Çözüm |
|-------|-------|-------|
| `UnitOfWork` içinde `new PostRepository(_context)` — DI bypass, somut tipe bağımlılık | `UnitOfWork.cs:19,22,25` | Repository'leri doğrudan enjekte et (1.4.A) |
| `services.AddScoped(typeof(IRepository<>), typeof(Repository<>))` — **hiçbir yerde kullanılmıyor**, ölü kayıt | `ServiceRegistration.cs:26` | Sil veya generic repository'yi gerçekten kullan |
| `IConfiguration` doğrudan controller'a enjekte — string tabanlı, tip güvenliği yok, `ValidateOnStart` yok | `AuthController.cs:17` | `IOptions<JwtOptions>` + `ValidateOnStart` |
| `DateTime.UtcNow` doğrudan kullanımı — enjekte edilemez, test edilemez | `BaseEntity.cs:7,12,17` | `TimeProvider` (.NET 8+) enjekte et |
| `User.FindFirst(ClaimTypes.NameIdentifier)` her controller'da tekrar | `PostController.cs:114`, `CommentController.cs:102` | `ICurrentUserService` |
| Implementation'lar `public` — dışarıdan `new`'lenebilir | Tüm servis/repository sınıfları | `internal sealed` yap + `InternalsVisibleTo` test için |

**`ICurrentUserService` örneği:**

```csharp
// Blog.Application/Abstractions/ICurrentUserService.cs
public interface ICurrentUserService
{
    string? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}

// Blog.Infrastructure/Services/CurrentUserService.cs
internal sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);
    public string? Email  => User?.FindFirstValue(ClaimTypes.Email);
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public bool IsInRole(string role) => User?.IsInRole(role) ?? false;
}
```

Böylece handler'lar `HttpContext`'i hiç bilmez → **konsol uygulamasından veya background job'dan da çağrılabilir** hale gelir, ve testte tek satırla mock'lanır.

## 3.4 `TimeProvider` — Zamanın Test Edilebilir Hale Getirilmesi

**Mevcut durum**
```csharp
public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
```
Ek olarak, EF konfigürasyonlarında `HasDefaultValueSql("GETUTCDATE()")` var — **iki ayrı zaman kaynağı**. C# değeri her zaman gönderildiği için SQL default'u pratikte hiç çalışmıyor; bu yanıltıcı bir tasarım.

**Sorun**
- "Son 7 günün post'ları" veya "token 60 dakika sonra expire olur" gibi kuralları test edemezsin — `Thread.Sleep` yazmak zorunda kalırsın.
- Zaman, gizli (implicit) bir bağımlılıktır. Constructor'a bakınca göremezsin.

**Refactoring:** .NET 8+ ile gelen `TimeProvider`'ı kullan.

```csharp
// Blog.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs
public sealed class AuditableEntityInterceptor(
    TimeProvider clock,
    ICurrentUserService currentUser) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (eventData.Context is not null)
            ApplyAudit(eventData.Context);

        return base.SavingChangesAsync(eventData, result, ct);
    }

    private void ApplyAudit(DbContext context)
    {
        var now    = clock.GetUtcNow().UtcDateTime;
        var userId = currentUser.UserId;

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.SetCreated(now, userId);
                    break;

                // Sahip olunan (owned) koleksiyon değişse bile parent'ı güncellenmiş say
                case EntityState.Modified or EntityState.Unchanged when entry.HasChangedOwnedEntities():
                    entry.Entity.SetUpdated(now, userId);
                    break;

                // Soft delete: DELETE komutunu UPDATE'e çevir
                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.MarkAsDeleted(now, userId);
                    break;
            }
        }
    }
}
```

**Bu tek interceptor 3 hatayı birden çözüyor:**
- **B2** — `UpdatedAt` artık otomatik doluyor.
- **B6** — `Remove()` çağrılsa bile hard delete olmuyor, soft delete'e dönüşüyor. İki semantik tekleşiyor.
- Audit alanları (`CreatedBy`/`UpdatedBy`) bedava geliyor.

**Testte:**
```csharp
// Microsoft.Extensions.TimeProvider.Testing
var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
var token = new JwtTokenGenerator(options, clock).Generate(...);

clock.Advance(TimeSpan.FromMinutes(61));
Assert.True(token.ExpiresAtUtc < clock.GetUtcNow());   // deterministik, Sleep yok
```

## 3.5 Test Edilebilirliği Artıracak Öneriler

**Mevcut durum:** Testler tamamen boş.
```csharp
[Fact] public void Test1() { }              // Blog.UnitTests — vacuously passing
[Test] public void Test1() { Assert.Pass(); }  // Blog.IntegrationTests
```
Ayrıca **iki farklı test framework'ü** (xUnit + NUnit) kullanılıyor. `Blog.UnitTests` hiçbir projeye referans vermiyor — yani test edilecek kodu göremiyor bile.

### Öneri A — Test piramidini kur

| Katman | Framework | Ne test edilir | Hedef |
|--------|-----------|----------------|-------|
| Domain unit | xUnit + FluentAssertions | Entity invariantları, Value Object kuralları, domain event üretimi | %90+ coverage, saniyeler |
| Application unit | xUnit + NSubstitute | Handler iş kuralları (repository mock'lu), Specification kriterleri, Behavior'lar | %80+ coverage |
| Architecture | NetArchTest | Katman bağımlılıkları, naming, `sealed` kuralları | Tüm kurallar |
| Integration | xUnit + WebApplicationFactory + Testcontainers | Uçtan uca HTTP → gerçek SQL Server | Kritik akışlar |

### Öneri B — Domain testi (bağımlılık sıfır, milisaniyeler)

```csharp
public class SlugTests
{
    [Theory]
    [InlineData("Merhaba Dünya",           "merhaba-dunya")]
    [InlineData("  C# ve .NET İpuçları!  ", "c-ve-net-ipuclari")]
    [InlineData("Çift---Tire",             "cift-tire")]
    public void FromTitle_ShouldProduceUrlSafeSlug(string title, string expected)
        => Slug.FromTitle(title).Value.Should().Be(expected);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Büyük Harf")]
    [InlineData("bosluk var")]
    public void Create_ShouldFail_ForInvalidInput(string input)
        => Slug.Create(input).IsFailure.Should().BeTrue();
}

public class PostTests
{
    [Fact]
    public void AddComment_ShouldRaiseDomainEvent()
    {
        var post = PostBuilder.New().Build();          // Builder pattern

        post.AddComment("Harika yazı!", authorId: "user-1");

        post.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<CommentAddedDomainEvent>();
        post.Comments.Should().HaveCount(1);
    }

    [Fact]
    public void AddComment_ShouldThrow_WhenLimitExceeded()
    {
        var post = PostBuilder.New().WithComments(PostRules.MaxComments).Build();

        var act = () => post.AddComment("bir tane daha", "user-1");

        act.Should().Throw<DomainException>()
           .WithMessage("*more than*");
    }
}
```

### Öneri C — Handler testi (veritabanı yok)

```csharp
public class CreatePostCommandHandlerTests
{
    private readonly IPostRepository _posts       = Substitute.For<IPostRepository>();
    private readonly ICategoryRepository _cats    = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork _uow             = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUserService _user    = Substitute.For<ICurrentUserService>();

    private CreatePostCommandHandler Sut => new(_posts, _cats, _user, _uow);

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenSlugAlreadyExists()
    {
        _cats.AnyAsync(Arg.Any<Specification<Category>>(), Arg.Any<CancellationToken>()).Returns(true);
        _posts.AnyAsync(Arg.Any<Specification<Post>>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await Sut.Handle(new CreatePostCommand("Başlık", "İçerik", "mevcut-slug", 1), default);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Post.SlugConflict");

        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```
> Dikkat: `_uow.DidNotReceive().SaveChangesAsync()` assertion'ı — sadece dönüş değerini değil, **yan etkinin olmadığını** da doğruluyor. Bu, mülakatta fark yaratan bir detaydır.

### Öneri D — Integration testi (Testcontainers)

```csharp
public sealed class BlogApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _db = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<BlogDbContext>>();
            services.AddDbContext<BlogDbContext>(o => o.UseSqlServer(_db.GetConnectionString()));
        });
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<BlogDbContext>().Database.MigrateAsync();
    }

    public new async Task DisposeAsync() => await _db.DisposeAsync();
}
```
> **Neden InMemory provider değil?** InMemory provider ilişkisel kısıtları (unique index, FK, cascade) uygulamaz ve global query filter davranışı farklıdır. "Testler geçiyor ama production'da patlıyor" durumunun ana kaynağıdır. Bunu mülakatta söylemek güçlü bir sinyaldir.

### Öneri E — Kod tarafında test edilebilirliği artıran değişiklikler

| Değişiklik | Kazanç |
|-----------|--------|
| `TimeProvider` enjeksiyonu | Zaman bağımlı kurallar deterministik test edilir |
| `ICurrentUserService` | Handler'lar `HttpContext` olmadan test edilir |
| Result Pattern | Assertion `Assert.Throws` yerine `result.Error.Code` — daha spesifik |
| `IUnitOfWork` sadeleşmesi | Mock kurulumu 3 property'den 1 metoda düşer |
| Specification | Sorgu mantığı DB olmadan `Criteria.Compile()` ile test edilir |
| CQRS handler'lar | Controller katmanı atlanarak use-case doğrudan test edilir |
| `internal sealed` + `InternalsVisibleTo` | Public API yüzeyi küçülür, testler yine erişir |

---

# 4. Kod Kalitesi — Code Smell Envanteri

## 4.1 Long Method

| Konum | Ölçü | Sorun |
|-------|------|-------|
| `AuthController.Login` | ~42 satır, 3 catch bloğu | HTTP + doğrulama + token + response inşası |
| `AuthController.GenerateJwtTokenAsync` | ~30 satır | Yanlış katmanda + tek metotta 5 adım |
| `PostService.UpdateAsync` | ~38 satır, 5 guard clause | Validation + 3 iş kuralı + persist |
| `CategoryController.GetAll` | ~20 satır | try/catch + N+1 döngü + mapping |

**Çözüm:** Result Pattern + Global Exception Handler + Validation Behavior uygulandığında bu metotların hepsi 3-8 satıra iner. `try/catch` blokları toplam **~180 satır** yer kaplıyor ve sıfır iş değeri taşıyor.

## 4.2 God Class / God Interface

| Konum | Sorun |
|-------|-------|
| `IPostService` | 9 metot — CRUD + query + `AddCommentAsync` + `GetCommentCountAsync`. Yorum işleri neden Post servisinde? |
| `ICategoryService` | 8 metot, 5'i pass-through |
| `AuthController` | 5 sorumluluk (bkz. 1.1.A) |
| `BlogDbContext` | Persistence + Identity + config + `OnConfiguring` |

**Çözüm:** CQRS — her use-case tek bir handler sınıfı. `IPostService` 9 metotluk bir arayüz yerine 9 küçük handler olur.

## 4.3 Primitive Obsession

```csharp
CreateAsync(string title, string content, string slug, string authorId, int categoryId, CancellationToken ct)
```
- 4 ardışık `string` — yer değiştirme derleyici tarafından yakalanmaz.
- `slug` bir domain kavramı ama primitive.
- `authorId` bir `string`, `Post.AuthorId` ile aynı tip ama farklı anlam taşıyor olabilir.
- `count`, `categoryId`, `postId` — hepsi çıplak `int`, negatif olabilir.

**Çözüm:** Value Object (`Slug`, `Title`, `UserId`) + Command object (bkz. 2.2.3).

## 4.4 Feature Envy

| Konum | Sorun |
|-------|-------|
| `CategoryService.GetPostCountAsync` | `Category`'nin `Posts` koleksiyonunu çekip servis içinde `.Count` alıyor. Bu bilgi domain'e ait — ya `Category.PostCount` computed property olmalı ya da DB'de `CountAsync`. |
| `PostService.GetCommentCountAsync` | Aynı — tüm yorumları çekip `.Count`. |
| Controller `MapToDto` | Entity'nin 8 property'sini tek tek okuyor. Entity'ye çok yakın, controller'a çok uzak. |
| `PostService.AddCommentAsync` | `Comment` yaratıp `Post`'a ekliyor — bu `Post` aggregate'inin işi. |

## 4.5 Shotgun Surgery

| Değişiklik | Kaç dosya etkilenir |
|-----------|---------------------|
| Hata response formatını değiştirmek | 3 controller × ~7 action = **~21 yer** |
| Yeni bir entity eklemek | `IUnitOfWork` + `UnitOfWork` + `IRepository` + repo + servis + interface + controller + DI = **8 dosya** |
| Loglama formatını değiştirmek | Her `catch` bloğu |
| Bir DTO'ya alan eklemek | DTO + ilgili `MapToDto` (bazen 2 controller) |
| Validasyon kuralı eklemek | Servis guard clause + domain `SetX` + DTO annotation = **3 yer** |

**Çözüm:** Behavior/Middleware ile merkezileştirme + CQRS ile dikey dilimleme (vertical slice).

## 4.6 Tight Coupling

| Bağımlılık | Sorun |
|-----------|-------|
| `AuthController` → `Blog.Infrastructure.Identity` | Presentation → Infrastructure |
| `Blog.Application` → `Microsoft.EntityFrameworkCore` | Application → ORM |
| `Blog.Domain` → `EntityFrameworkCore.Tools` | Domain → Tooling |
| `UnitOfWork` → `new PostRepository(...)` | Somut sınıfa doğrudan bağımlılık |
| `Repository<T>` → `BlogDbContext` (concrete) | `IBlogDbContext` soyutlaması yok |
| `BaseEntity` → `DateTime.UtcNow` | Statik, gizli, test edilemez bağımlılık |
| Controller → `ClaimTypes.NameIdentifier` | Presentation'a gömülü kimlik detayı |

## 4.7 Magic Number / Magic String

| Değer | Konum | Çözüm |
|-------|-------|-------|
| `"Unknown"` | `PostController.cs:209` | Projection ile gereksiz hale getir |
| `"Admin"` | `CategoryController.cs:87,117,152` | `Roles.Admin` sabiti **zaten var**, kullanılmıyor |
| `500`, `"An error occurred while..."` | ~20 yerde | `ProblemDetails` + `StatusCodes` sabitleri |
| `?? 60` (token expiry) | `AuthController.cs:132` | `JwtOptions.ExpirationMinutes` default |
| `100`, `500`, `1000`, `200`, `250` | Tüm `*Configuration.cs` | Domain sabitlerinden türet: `HasMaxLength(Slug.MaxLength)` — böylece domain ve DB **tek kaynaktan** beslenir |
| `"admin@blog.com"` / `"Admin123*"` | `IdentitySeeder.cs:34-35` | Config/User Secrets. **Production'da asla hardcoded admin parolası olmamalı.** |
| `5`, `TimeSpan.FromMinutes(5)` | `ServiceRegistration.cs:53-54` | `IdentityOptions` config binding |

**Domain sabiti örneği:**
```csharp
// Blog.Domain/Constants/PostRules.cs
public static class PostRules
{
    public const int MaxTitleLength   = 200;
    public const int MaxContentLength = 50_000;
    public const int MaxComments      = 1_000;
}

// Domain'de kullanımı
public void SetTitle(string title)
{
    if (title.Length > PostRules.MaxTitleLength)
        throw new DomainException($"Başlık en fazla {PostRules.MaxTitleLength} karakter olabilir.");
    ...
}

// EF konfigürasyonunda AYNI sabit
builder.Property(x => x.Title).HasMaxLength(PostRules.MaxTitleLength);
```
> Bu, "domain kuralı ile DB şeması senkronizasyonu"nu derleme zamanında garanti eder. Küçük ama mülakatta dikkat çeken bir detay.

## 4.8 Duplicate Code

| Tekrar | Adet |
|--------|------|
| `try { } catch (InvalidOperationException) { } catch (ArgumentException) { } catch (Exception) { }` | ~20 |
| `MapToDto` metodu | 3 |
| `ArgumentException.ThrowIfNullOrWhiteSpace` guard blokları | ~25 |
| `User.FindFirst(ClaimTypes.NameIdentifier)` + null kontrolü | 2 |
| "isim/slug zaten var mı" kontrolü (`CategoryService` + `PostService`, create ve update'te) | 4 |
| `HasDefaultValueSql("GETUTCDATE()")` + `HasQueryFilter(x => !x.IsDeleted)` | 3 configuration |

**Son madde için çözüm — konvansiyon bazlı otomatik uygulama:**
```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(BlogDbContext).Assembly);

    // BaseEntity'den türeyen TÜM entity'lere soft-delete filtresini otomatik uygula.
    // Yeni entity eklendiğinde unutma riski ortadan kalkar.
    foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                 .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)))
    {
        var parameter = Expression.Parameter(entityType.ClrType, "e");
        var property  = Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
        var filter    = Expression.Lambda(Expression.Not(property), parameter);

        modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
    }
}
```

## 4.9 Ek Bulgular

| Bulgu | Konum | Not |
|-------|-------|-----|
| Non-SARGable sorgu | `CategoryRepository.cs:21` — `c.Name.ToLower() == name.ToLower()` | `ToLower()` **index kullanımını engeller**. SQL Server collation'ı zaten case-insensitive; `c.Name == name` yeterli. Gerekiyorsa `EF.Functions.Collate()` kullan. |
| `AsNoTracking` hiç kullanılmıyor | Tüm read sorguları | Salt-okunur sorgularda change tracker'ı doldurmak gereksiz bellek + CPU |
| Sayfalama yok | `GetAllAsync`, `GetAllOrderedByNameAsync` | Tablo büyüdükçe lineer bozulma |
| Naming ihlali | `Comment.setContent` | PascalCase olmalı |
| `Roles` `class` olarak tanımlı | `Roles.cs:7` | `static class` olmalı — instance yaratılabiliyor |
| Nullable ihlali | `Post.Title/Content/Slug/AuthorId` — non-nullable ama private ctor'da atanmıyor | CS8618; `= null!` veya `required` gerekli |
| Kullanılmayan `using`'ler | `Category.cs`, `Roles.cs` — `System.Text`, `System.Collections.Generic` | Temizlenmeli |
| Cascading soft-delete yok | `CategoryService.DeleteAsync` | Kategori soft-delete olunca post'ları `Restrict` FK ile öksüz kalıyor; query filter yüzünden `Category` null döner |
| `[HttpGet("{id}")]` — route constraint yok | Tüm controller'lar | `{id:int}` olmalı; aksi halde `/api/post/abc` 400 yerine route eşleşmemesi verir |
| Ölü proje | `BlogProje/` | Solution'da yok, sadece "Hello World!" |
| İki test framework'ü | xUnit + NUnit | Tek framework'te birleştir |

---

# 5. Senior Seviyesinde Katkılar

## 5.1 Global Exception Handling (.NET 8+ `IExceptionHandler`)

**Mevcut durum:** Her action'da 3 katmanlı `try/catch`; `app.UseExceptionHandler("/Error")` var ama `/Error` endpoint'i **tanımlı değil**.

**Sorun:** ~180 satır tekrar; hata formatı standart değil (`new { message = ... }` — RFC 7807 değil); exception detayı client'a sızma riski.

**İlgili prensip:** SRP + DRY + Middleware/Chain of Responsibility

```csharp
// Blog.WebUI/Middleware/GlobalExceptionHandler.cs
internal sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment env) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var traceId = httpContext.TraceIdentifier;

        logger.LogError(exception,
            "İşlenmemiş hata. TraceId: {TraceId}, Path: {Path}",
            traceId, httpContext.Request.Path);

        var (status, title) = exception switch
        {
            ValidationException      => (StatusCodes.Status400BadRequest,  "Doğrulama hatası"),
            DomainException          => (StatusCodes.Status400BadRequest,  "İş kuralı ihlali"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Yetkisiz"),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Eşzamanlılık çakışması"),
            OperationCanceledException   => (StatusCodes.Status499ClientClosedRequest, "İstek iptal edildi"),
            _                        => (StatusCodes.Status500InternalServerError, "Sunucu hatası")
        };

        var problem = new ProblemDetails
        {
            Status   = status,
            Title    = title,
            Instance = httpContext.Request.Path,
            // Production'da exception mesajı SIZDIRILMAZ
            Detail   = env.IsDevelopment() ? exception.ToString() : "Beklenmeyen bir hata oluştu."
        };
        problem.Extensions["traceId"] = traceId;

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, ct);

        return true;
    }
}

// Program.cs
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
app.UseExceptionHandler();
```

**Avantajlar:** ~180 satır silinir; tüm API'de tutarlı RFC 7807 formatı; `traceId` ile log korelasyonu; production'da bilgi sızıntısı engellenir.

**Mülakat anlatımı:**
> "Her controller action'ında üç katmanlı try/catch vardı — yaklaşık 180 satır tekrar. .NET 8'in `IExceptionHandler` arayüzüyle merkezi hale getirdim ve `ProblemDetails` (RFC 7807) formatına geçtim. İki detaya dikkat ettim: exception detayı sadece Development'ta dönüyor, ve her response'a `traceId` ekliyorum ki müşteri bir hata bildirdiğinde loglarda tek sorguyla bulabileyim."

---

## 5.2 Domain Events

Bkz. 2.2.4 — tam implementasyon orada.

**Ek not — dispatch zamanlaması:** `SavingChanges` (commit öncesi) vs `SavedChanges` (commit sonrası) tercihi mülakatta sorulur:
- **`SavingChanges`**: event handler'ları aynı transaction içinde çalışır → atomik, ama yavaş handler transaction'ı uzatır.
- **`SavedChanges`**: commit garantili, ama handler patlarsa yan etki kaybolur → **Outbox pattern** bunu çözer (5.9).

---

## 5.3 Pipeline Behaviors (Decorator + Chain of Responsibility)

**Mevcut durum:** Yok. Loglama, validasyon, transaction yönetimi her metoda elle yazılıyor.

### Validation Behavior

```csharp
internal sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var failures = (await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, ct))))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0)
            return await next();

        // Exception fırlatmak yerine Result döndür — akış kontrolü için exception kullanma
        var error = new ValidationError(
            failures.Select(f => Error.Validation(f.PropertyName, f.ErrorMessage)).ToArray());

        return CreateValidationResult<TResponse>(error);
    }

    private static TResult CreateValidationResult<TResult>(ValidationError error) where TResult : Result
    {
        if (typeof(TResult) == typeof(Result))
            return (TResult)(object)Result.Failure(error);

        // Result<T> için reflection ile generic Failure<T> çağır
        object failure = typeof(Result)
            .GetMethod(nameof(Result.Failure))!
            .MakeGenericMethod(typeof(TResult).GenericTypeArguments[0])
            .Invoke(null, [error])!;

        return (TResult)failure;
    }
}
```

```csharp
// Validator — handler'da guard clause kalmaz
internal sealed class CreatePostCommandValidator : AbstractValidator<CreatePostCommand>
{
    public CreatePostCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Başlık zorunludur.")
            .MaximumLength(PostRules.MaxTitleLength);

        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(PostRules.MaxContentLength);

        RuleFor(x => x.Slug)
            .NotEmpty()
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$")
                .WithMessage("Slug yalnızca küçük harf, rakam ve tire içerebilir.");

        RuleFor(x => x.CategoryId).GreaterThan(0);
    }
}
```

### Logging Behavior

```csharp
internal sealed class RequestLoggingBehavior<TRequest, TResponse>(
    ILogger<RequestLoggingBehavior<TRequest, TResponse>> logger,
    ICurrentUserService currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var name = typeof(TRequest).Name;

        // Scope: bu request boyunca üretilen TÜM loglara bu alanlar otomatik eklenir
        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["RequestName"] = name,
            ["UserId"]      = currentUser.UserId
        });

        logger.LogInformation("{RequestName} başladı", name);

        var stopwatch = Stopwatch.StartNew();
        var response  = await next();
        stopwatch.Stop();

        if (response.IsSuccess)
            logger.LogInformation("{RequestName} tamamlandı ({Elapsed} ms)", name, stopwatch.ElapsedMilliseconds);
        else
            logger.LogWarning("{RequestName} başarısız: {ErrorCode} — {ErrorMessage} ({Elapsed} ms)",
                name, response.Error.Code, response.Error.Message, stopwatch.ElapsedMilliseconds);

        if (stopwatch.ElapsedMilliseconds > 500)
            logger.LogWarning("YAVAŞ İSTEK: {RequestName} {Elapsed} ms sürdü", name, stopwatch.ElapsedMilliseconds);

        return response;
    }
}
```

### Transaction Behavior

```csharp
// Sadece Command'lar için — marker interface ile ayrıştırma
internal sealed class TransactionBehavior<TRequest, TResponse>(BlogDbContext context)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>, ITransactionalRequest
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        // Zaten bir transaction varsa yenisini açma (nested call koruması)
        if (context.Database.CurrentTransaction is not null)
            return await next();

        var strategy = context.Database.CreateExecutionStrategy();   // retry ile uyumlu

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(ct);

            var response = await next();

            if (response is Result { IsFailure: true })
            {
                await transaction.RollbackAsync(ct);
                return response;
            }

            await transaction.CommitAsync(ct);
            return response;
        });
    }
}
```

**Avantajlar:** Cross-cutting concern'ler **tek satır DI kaydıyla** tüm handler'lara uygulanır. Handler'lar sadece iş mantığı içerir. Yeni behavior eklemek hiçbir handler'ı değiştirmez. Bu, Decorator ve Chain of Responsibility'nin gerçek dünya uygulamasıdır.

**Mülakat anlatımı:**
> "Validasyon, loglama ve transaction yönetimi her metoda kopyalanmıştı. MediatR pipeline behavior'ları ekledim — bunlar aslında Decorator ve Chain of Responsibility pattern'lerinin birleşimi: her behavior `next()`'i çağırarak zinciri devam ettiriyor ve öncesinde/sonrasında davranış ekleyebiliyor. Validation behavior'ında bir detaya dikkat ettim: `ValidationException` fırlatmak yerine `Result` döndürüyorum, çünkü validasyon hatası beklenen bir sonuç. Transaction behavior'ında ise `ITransactionalRequest` marker'ı kullandım ki query'ler gereksiz transaction açmasın, ve `CreateExecutionStrategy` ile EF'in retry politikasıyla uyumlu çalışmasını sağladım — bu ikisini birlikte kullanmazsan EF runtime exception atar."

---

## 5.4 Caching (Decorator + Cache-Aside)

```csharp
// Blog.Application/Abstractions/Caching/ICacheService.cs
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken ct = default);
    Task RemoveAsync(string key, CancellationToken ct = default);
    Task RemoveByPrefixAsync(string prefix, CancellationToken ct = default);
}

// Query'ler için marker
public interface ICachedQuery
{
    string CacheKey { get; }
    TimeSpan? Expiration { get; }
}
```

```csharp
internal sealed class CachingBehavior<TRequest, TResponse>(
    ICacheService cache,
    ILogger<CachingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICachedQuery, IRequest<TResponse>
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var cached = await cache.GetAsync<TResponse>(request.CacheKey, ct);
        if (cached is not null)
        {
            logger.LogDebug("Cache HIT: {Key}", request.CacheKey);
            return cached;
        }

        logger.LogDebug("Cache MISS: {Key}", request.CacheKey);
        var response = await next();

        // Sadece BAŞARILI sonuçlar cache'lenir — hata cache'lemek klasik bir tuzaktır
        if (response.IsSuccess)
            await cache.SetAsync(request.CacheKey, response, request.Expiration, ct);

        return response;
    }
}
```

```csharp
// Kullanım — query'ye tek arayüz eklemek yeterli
public sealed record GetPostBySlugQuery(string Slug)
    : IRequest<Result<PostResponse>>, ICachedQuery
{
    public string CacheKey    => $"posts:slug:{Slug}";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(10);
}

// Invalidation — Domain Event handler'ı üzerinden
internal sealed class InvalidatePostCacheHandler(ICacheService cache)
    : INotificationHandler<PostPublishedDomainEvent>,
      INotificationHandler<PostUpdatedDomainEvent>
{
    public Task Handle(PostPublishedDomainEvent e, CancellationToken ct) => Invalidate(e.Slug, ct);
    public Task Handle(PostUpdatedDomainEvent   e, CancellationToken ct) => Invalidate(e.Slug, ct);

    private async Task Invalidate(string slug, CancellationToken ct)
    {
        await cache.RemoveAsync($"posts:slug:{slug}", ct);
        await cache.RemoveByPrefixAsync("posts:list:", ct);
    }
}
```

> **Mülakat detayı:** Cache invalidation'ı Domain Event'e bağlamak, "cache invalidation is one of the two hard problems" klişesine somut bir cevaptır. Cache'i temizleme sorumluluğu, veriyi değiştiren handler'a değil, olayı dinleyen ayrı bir sınıfa aittir (SRP).

---

## 5.5 Structured Logging + Correlation ID (Serilog)

```csharp
// Program.cs
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .Enrich.WithCorrelationId()
    .WriteTo.Console(new CompactJsonFormatter())      // Yapılandırılmış, sorgulanabilir
    .WriteTo.Seq(context.Configuration["Seq:ServerUrl"]!));

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} → {StatusCode} ({Elapsed:0.0} ms)";

    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("UserId",    httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier));
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
        diagnosticContext.Set("ClientIp",  httpContext.Connection.RemoteIpAddress?.ToString());
    };

    // Health check gürültüsünü bastır
    options.GetLevel = (httpContext, elapsed, ex) =>
        ex is not null                                   ? LogEventLevel.Error :
        httpContext.Response.StatusCode >= 500           ? LogEventLevel.Error :
        httpContext.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose :
        elapsed > 1000                                   ? LogEventLevel.Warning :
                                                           LogEventLevel.Information;
});
```

> **Mülakat detayı:** `_logger.LogError(ex, "Error creating post")` gibi mesaj-tabanlı log yerine yapılandırılmış log kullanmak; `{UserId}` ve `{RequestName}` gibi alanların **sorgulanabilir** olması. "Dün 500 alan tüm kullanıcıları bul" sorusunun cevabı grep değil, bir Seq/Elastic sorgusu olmalı.

---

## 5.6 Audit Logging

`AuditableEntityInterceptor` (3.4) `CreatedBy`/`UpdatedBy` alanlarını doldurur. Bir adım ötesi — **değişiklik geçmişi**:

```csharp
public sealed class AuditTrailInterceptor(ICurrentUserService currentUser, TimeProvider clock)
    : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (eventData.Context is null) return result;

        var entries = eventData.Context.ChangeTracker.Entries<BaseEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            var audit = new AuditLog
            {
                EntityName = entry.Entity.GetType().Name,
                EntityId   = entry.Entity.Id,
                Action     = entry.State.ToString(),
                UserId     = currentUser.UserId,
                Timestamp  = clock.GetUtcNow().UtcDateTime,
                OldValues  = SerializeValues(entry, original: true),
                NewValues  = SerializeValues(entry, original: false)
            };

            eventData.Context.Set<AuditLog>().Add(audit);
        }

        return await base.SavingChangesAsync(eventData, result, ct);
    }

    private static string? SerializeValues(EntityEntry entry, bool original)
    {
        var props = entry.Properties
            .Where(p => !p.Metadata.IsPrimaryKey() && (original ? entry.State != EntityState.Added
                                                               : entry.State != EntityState.Deleted))
            .Where(p => entry.State != EntityState.Modified || p.IsModified)
            .ToDictionary(p => p.Metadata.Name, p => original ? p.OriginalValue : p.CurrentValue);

        return props.Count == 0 ? null : JsonSerializer.Serialize(props);
    }
}
```

> **Mülakat detayı:** "Bu kaydı kim, ne zaman, neyi değiştirerek güncelledi?" sorusunun cevabı. GDPR/KVKK uyumu ve finansal sistemlerde zorunlu. Interceptor ile yapıldığı için **hiçbir handler'a dokunmadan** tüm entity'leri kapsar.

---

## 5.7 Retry Policies + Circuit Breaker (Polly / `Microsoft.Extensions.Resilience`)

```csharp
// Program.cs — .NET 8+ resilience pipeline
builder.Services.AddResiliencePipeline("external-api", pipeline =>
{
    pipeline
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay            = TimeSpan.FromSeconds(1),
            BackoffType      = DelayBackoffType.Exponential,
            UseJitter        = true,      // Thundering herd önlemi
            ShouldHandle     = new PredicateBuilder()
                .Handle<HttpRequestException>()
                .Handle<TimeoutRejectedException>()
        })
        .AddCircuitBreaker(new CircuitBreakerStrategyOptions
        {
            FailureRatio     = 0.5,                        // %50 hata oranı
            SamplingDuration = TimeSpan.FromSeconds(30),
            MinimumThroughput = 10,                        // en az 10 istek olsun
            BreakDuration    = TimeSpan.FromSeconds(30)    // devreyi 30 sn aç
        })
        .AddTimeout(TimeSpan.FromSeconds(10));
});
```
Veritabanı tarafında EF'in kendi retry mekanizması:
```csharp
options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(
    maxRetryCount: 3,
    maxRetryDelay: TimeSpan.FromSeconds(5),
    errorNumbersToAdd: null));
```

> **Mülakat detayı — bunu bilmek fark yaratır:** `EnableRetryOnFailure` ile manuel `BeginTransaction` **birlikte kullanılamaz**; `CreateExecutionStrategy().ExecuteAsync(...)` sarmalayıcısı şarttır (bkz. 5.3 TransactionBehavior). Bu, gerçek projede karşılaşılan bir hatadır ve bilmek deneyim sinyali verir.
>
> Ayrıca: **Retry ve Circuit Breaker birlikte kullanılır.** Retry geçici hataları emer; Circuit Breaker kalıcı arıza durumunda sistemin kendini yormasını (ve bağımlı servisi daha da boğmasını) engeller. `UseJitter` olmadan tüm istemciler aynı anda tekrar dener — "thundering herd".

---

## 5.8 Health Checks

```csharp
builder.Services.AddHealthChecks()
    .AddDbContextCheck<BlogDbContext>(
        name: "database",
        failureStatus: HealthStatus.Unhealthy,
        tags: ["ready", "db"])
    .AddRedis(
        builder.Configuration.GetConnectionString("Redis")!,
        name: "redis",
        failureStatus: HealthStatus.Degraded,     // Redis yoksa yavaşlarız, ölmeyiz
        tags: ["ready", "cache"])
    .AddCheck<OutboxHealthCheck>("outbox", tags: ["ready"]);

// Liveness: "process ayakta mı?" — hiçbir bağımlılık kontrol edilmez
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// Readiness: "trafik alabilir miyim?" — bağımlılıklar kontrol edilir
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate    = check => check.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
```

> **Mülakat detayı:** Liveness ve readiness ayrımı Kubernetes'te kritiktir. Liveness başarısız → pod **restart edilir**. Readiness başarısız → pod **trafikten çıkarılır ama yaşar**. Veritabanı geçici olarak erişilemezse pod'u restart etmek durumu kötüleştirir — bu yüzden DB kontrolü readiness'ta olmalı, liveness'ta değil. Bu ayrımı bilmek "production görmüş" sinyalidir.

---

## 5.9 Outbox Pattern

**Sorun:** `PostPublishedDomainEvent` yayınlandı, mail gönderilecek. Ama transaction commit oldu, sonra uygulama çöktü → **event kayboldu**. Ya da mail servisi çağrıldı, sonra transaction rollback oldu → **olmayan bir post için mail gitti**. Bu "dual write problem"dir.

**Çözüm:** Event'i, iş verisiyle **aynı transaction içinde** bir `OutboxMessages` tablosuna yaz. Ayrı bir background worker bunları okur ve işler.

```csharp
// Blog.Domain/Common/OutboxMessage.cs
public sealed class OutboxMessage
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public string Type { get; init; } = null!;         // Event tipinin tam adı
    public string Content { get; init; } = null!;      // JSON payload
    public DateTime OccurredOnUtc { get; init; }
    public DateTime? ProcessedOnUtc { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; }
}
```

```csharp
// Interceptor: domain event'leri PUBLISH ETMEK yerine outbox'a YAZAR — aynı transaction'da
public sealed class OutboxInterceptor(TimeProvider clock) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (eventData.Context is null) return base.SavingChangesAsync(eventData, result, ct);

        var messages = eventData.Context.ChangeTracker
            .Entries<BaseEntity>()
            .Select(e => e.Entity)
            .SelectMany(entity =>
            {
                var events = entity.DomainEvents.ToList();
                entity.ClearDomainEvents();
                return events;
            })
            .Select(domainEvent => new OutboxMessage
            {
                Type          = domainEvent.GetType().AssemblyQualifiedName!,
                Content       = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                OccurredOnUtc = clock.GetUtcNow().UtcDateTime
            })
            .ToList();

        // KRİTİK: aynı DbContext, aynı SaveChanges, aynı transaction → atomik
        eventData.Context.Set<OutboxMessage>().AddRange(messages);

        return base.SavingChangesAsync(eventData, result, ct);
    }
}
```

```csharp
// Background processor
internal sealed class OutboxProcessor(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    private const int BatchSize = 20;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));

        while (await timer.WaitForNextTickAsync(ct))
        {
            try { await ProcessBatchAsync(ct); }
            catch (Exception ex) { logger.LogError(ex, "Outbox işleme hatası"); }
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db        = scope.ServiceProvider.GetRequiredService<BlogDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var messages = await db.Set<OutboxMessage>()
            .Where(m => m.ProcessedOnUtc == null && m.RetryCount < 5)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var message in messages)
        {
            try
            {
                var type = Type.GetType(message.Type)
                    ?? throw new InvalidOperationException($"Bilinmeyen event tipi: {message.Type}");

                var domainEvent = (IDomainEvent)JsonSerializer.Deserialize(message.Content, type)!;

                await publisher.Publish(domainEvent, ct);

                message.ProcessedOnUtc = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                message.RetryCount++;
                message.Error = ex.ToString();
                logger.LogError(ex, "Outbox mesajı işlenemedi: {MessageId} (deneme {Retry})",
                    message.Id, message.RetryCount);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
```

**Mülakat anlatımı:**
> "Domain event'leri commit sonrası publish ediyordum ama bu 'dual write problem'ini çözmüyordu: transaction commit olup uygulama çökerse event kayboluyordu. Outbox pattern uyguladım — event'ler iş verisiyle aynı transaction'da bir outbox tablosuna yazılıyor, ayrı bir `BackgroundService` bunları poll edip publish ediyor. Bu **at-least-once** teslimat garantisi verir, dolayısıyla handler'ları **idempotent** yazmak gerekir; bunu event'in `EventId`'sini bir `ProcessedEvents` tablosunda tutarak sağlıyorum. Retry sayacı da ekledim ki zehirli mesaj (poison message) sonsuz döngüye girmesin."

---

## 5.10 Background Jobs

```csharp
// Basit periyodik işler için: BackgroundService + PeriodicTimer
internal sealed class StaleDataCleanupJob(IServiceScopeFactory scopeFactory, TimeProvider clock)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        while (await timer.WaitForNextTickAsync(ct))
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

            var cutoff = clock.GetUtcNow().UtcDateTime.AddDays(-90);

            // ExecuteDeleteAsync: entity'leri belleğe çekmeden tek SQL DELETE
            await db.Set<OutboxMessage>()
                .Where(m => m.ProcessedOnUtc != null && m.ProcessedOnUtc < cutoff)
                .ExecuteDeleteAsync(ct);
        }
    }
}
```
Daha karmaşık senaryolar için **Hangfire** (dashboard, retry, cron, persistent queue) veya **Quartz.NET** önerilir.

---

## 5.11 API Versioning

```csharp
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;                    // api-supported-versions header
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("X-Api-Version"));
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});
```
```csharp
[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/posts")]
public sealed class PostsController(ISender sender) : ControllerBase
{
    [HttpGet, MapToApiVersion("1.0")]
    public async Task<IActionResult> GetAllV1(...) { }

    [HttpGet, MapToApiVersion("2.0")]
    public async Task<IActionResult> GetPagedV2(...) { }   // sayfalama eklendi, breaking change
}
```

> **Mülakat açısı:** Versiyonlama, "breaking change'i nasıl yönetirsin?" sorusunun cevabıdır. Mevcut istemcileri kırmadan API'yi geliştirmenin standart yolu. Ayrıca deprecation politikası (`[Obsolete]` + `Sunset` header) anlatılabilir.

---

## 5.12 Rate Limiting (.NET 7+ yerleşik)

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Genel: kullanıcı/IP başına sabit pencere
    options.AddPolicy("per-user", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? httpContext.Connection.RemoteIpAddress?.ToString()
                          ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window      = TimeSpan.FromMinutes(1),
                QueueLimit  = 0
            }));

    // Login: brute-force koruması — çok daha sıkı
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window      = TimeSpan.FromMinutes(15)
            }));

    options.OnRejected = async (context, ct) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();

        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title  = "Çok fazla istek",
            Detail = "Lütfen bir süre bekleyip tekrar deneyin."
        }, ct);
    };
});

app.UseRateLimiter();

// Kullanım
[HttpPost("login"), EnableRateLimiting("auth")]
public async Task<IActionResult> Login(...) { }
```

> Login endpoint'i şu anda **tamamen korumasız** — Identity'nin lockout mekanizması var ama `CheckPasswordAsync` kullanıldığı için **lockout sayacı hiç artmıyor** (`SignInManager.PasswordSignInAsync(lockoutOnFailure: true)` kullanılmalı). Bu ek bir güvenlik bulgusu.

---

## 5.13 Feature Flags

```csharp
// Microsoft.FeatureManagement.AspNetCore
builder.Services.AddFeatureManagement()
    .AddFeatureFilter<PercentageFilter>()
    .AddFeatureFilter<TimeWindowFilter>()
    .AddFeatureFilter<TargetingFilter>();

// appsettings.json
// "FeatureManagement": {
//   "CommentModeration": true,
//   "NewSearchEngine": {
//     "EnabledFor": [{ "Name": "Percentage", "Parameters": { "Value": 25 } }]
//   }
// }
```
```csharp
[FeatureGate(FeatureFlags.CommentModeration)]
[HttpPost("{id:int}/moderate")]
public async Task<IActionResult> Moderate(...) { }

// Handler içinde
if (await _featureManager.IsEnabledAsync(FeatureFlags.NewSearchEngine))
    return await _elasticSearch.SearchAsync(query, ct);

return await _sqlSearch.SearchAsync(query, ct);
```

> **Mülakat açısı:** Feature flag'ler **trunk-based development** ve **deploy ≠ release** ayrımını mümkün kılar. Yarım kalmış özelliği main'e merge edip kapalı tutabilirsin; canary release / A-B test yapabilirsin; bir özellik production'da sorun çıkarırsa **deploy geri almadan** kapatabilirsin.

---

## 5.14 Event Driven Architecture (İleri Seviye)

Outbox pattern kurulduktan sonra doğal devam adımı: outbox mesajlarını in-process MediatR yerine bir **message broker**'a (RabbitMQ / Azure Service Bus) publish etmek — MassTransit ile.

```csharp
builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumers(typeof(ApplicationServiceRegistration).Assembly);

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration.GetConnectionString("RabbitMq"));

        cfg.UseMessageRetry(r => r.Exponential(
            retryLimit: 3,
            minInterval: TimeSpan.FromSeconds(1),
            maxInterval: TimeSpan.FromSeconds(30),
            intervalDelta: TimeSpan.FromSeconds(2)));

        cfg.ConfigureEndpoints(context);
    });
});
```

> **Dürüst değerlendirme:** Bir blog projesi için mikroservis ve message broker **over-engineering**'dir. Ama mülakatta *"Outbox pattern'i kurdum, çünkü ileride event'leri bir broker'a taşımak istersem uygulama kodunda hiçbir değişiklik gerekmeyecek — sadece `OutboxProcessor`'ın publish hedefi değişecek. Şu anki ölçek için in-process MediatR yeterli olduğundan broker eklemedim"* demek, **teknoloji seçimini gerekçelendirebildiğini** gösterir. Bu, gereksiz teknoloji eklemekten daha güçlü bir sinyaldir.

---

# 6. Puanlama

| Kriter | Puan | Gerekçe |
|--------|:----:|---------|
| **SOLID** | **4 / 10** | SRP: controller'lar ve `AuthController` çok sorumluluklu. OCP: her yeni sorgu arayüz değişikliği gerektiriyor. LSP: `Comment` encapsulation sözleşmesini kırıyor. ISP: `IUnitOfWork` ve `IRepository` ayrıştırılmamış. DIP: katman referansları ihlalli (Application→EF, Domain→EF Tools, WebUI→Infrastructure). Constructor injection tutarlı kullanımı ve entity'lerdeki invariant koruması artı puan. |
| **Design Patterns** | **3 / 10** | Repository ve Unit of Work *isim olarak* var ama ikisi de doğru uygulanmamış (UoW ownership hatası, aggregate sınırı ihlali). Specification, Result, CQRS, Domain Events, Value Object, Decorator, Strategy — hiçbiri yok. `IEntityTypeConfiguration` kullanımı doğru. |
| **Clean Architecture** | **4 / 10** | Katman ayrımı ve klasör yapısı doğru kurulmuş — bu değerli bir temel. Ancak bağımlılık kuralı **üç ayrı yerde** ihlal edilmiş. Composition Root karışık. Use-case'ler modellenmemiş, CRUD'a indirgenmiş. Mimari test yok. |
| **Maintainability** | **3 / 10** | ~180 satır tekrarlı try/catch, 3 kopya `MapToDto`, ~25 tekrarlı guard clause. Shotgun Surgery riski çok yüksek (hata formatı değişikliği = 21 dosya). Magic string'ler yaygın. `Roles` sabiti tanımlı ama kullanılmıyor. |
| **Scalability** | **2 / 10** | Hiçbir endpoint'te **sayfalama yok** — `GetAll` tüm tabloyu döner. N+1 sorgu problemi (B8). `AsNoTracking` hiç kullanılmıyor. Bellekte `.Count` alınıyor (B9). Cache yok. Non-SARGable `ToLower()` sorgusu index'i devre dışı bırakıyor. `nvarchar(max)` içerik kolonu liste sorgularında çekiliyor. |
| **Testability** | **1 / 10** | Testler **tamamen boş** (`Test1() { }`). `Blog.UnitTests` hiçbir projeye referans vermiyor. `DateTime.UtcNow` statik kullanımı zaman bağımlı testleri imkânsız kılıyor. `IUnitOfWork` mock yüzeyi geniş. `HttpContext` bağımlılığı handler'lara sızmış. İki farklı test framework'ü. |
| **Senior Level Engineering** | **2 / 10** | Global exception handling, structured logging, health check, rate limiting, API versioning, caching, resilience, feature flag, background job, outbox — **hiçbiri yok**. Secret'lar repo'da. CI/CD yok (`.github/workflows` boş). `.gitignore` bir klasör, 473 build artifact commit edilmiş. README yok. Tek commit. |
| | | |
| **GENEL ORTALAMA** | **2.7 / 10** | |

### Puanlama Notu

Bu puanlar **"Senior Backend Developer portföyü"** ölçütüne göre verildi, "öğrenci projesi" ölçütüne göre değil. Öğrenci projesi olarak değerlendirilse 6-7/10 alırdı: katman ayrımı, rich domain denemesi, `IEntityTypeConfiguration`, global query filter, JWT + role-based authorization ve `CancellationToken` disiplini — bunların hepsi doğru içgüdüler ve çoğu junior projede bulunmaz.

**Kritik gözlem:** Proje şu anda "isimleri doğru koymuş ama uygulamayı yarıda bırakmış" durumda. `IUnitOfWork` var ama yanlış; `Repository` var ama OCP kırıyor; rich domain var ama `Comment`'te yok. Mülakatçı bu tutarsızlığı fark eder ve "pattern'i neden kullandın?" diye sorar.

**İyi haber:** Aşağıdaki ilk 8 maddeyi uygulamak genel puanı **~6.5/10**'a, ilk 15 maddeyi uygulamak **~8/10**'a taşır. Temel sağlam olduğu için kazanç eğrisi dik.

---

# 7. Yol Haritası — Öncelik Sırasına Göre İlk 20 Geliştirme

| # | Geliştirme | Etki | Zorluk | Neden bu sırada |
|:-:|-----------|:----:|:------:|-----------------|
| 1 | **Repo hijyeni**: `.gitignore` klasörünü sil, gerçek `.gitignore` dosyası ekle, `bin/obj/.vs` (473 dosya) git'ten çıkar, `BlogProje/` ölü projesini sil, `README.md` yaz (mimari diyagramı + kurulum + tasarım kararları) | **Yüksek** | Kolay | GitHub'da profilini ilk 5 saniyede belirleyen şey bu. Kod kalitesinden önce gelir. |
| 2 | **Secret'ları repo'dan çıkar**: JWT `SecretKey` ve connection string → User Secrets / environment variable. Git geçmişini de temizle (`git-filter-repo`). `IdentitySeeder`'daki hardcoded admin parolasını config'e taşı | **Yüksek** | Kolay | Güvenlik açığı. Bir mülakatçı bunu görürse diğer her şey ikinci plana düşer. |
| 3 | **B1–B7 fonksiyonel hatalarını düzelt**: kategori güncellemesi, `UpdatedAt`, `CommentCount`, `CategoryName`, `FindAsync`→`FirstOrDefaultAsync`, tutarlı soft delete, `UnitOfWork.DisposeAsync` | **Yüksek** | Kolay | Çalışmayan kodun üstüne mimari inşa edilmez. |
| 4 | **Result Pattern** + `ProblemDetails` + `ToActionResult()` extension | **Yüksek** | Orta | Diğer refactoring'lerin (CQRS, Validation Behavior) üzerine oturacağı temel. Exception'ları akış kontrolünden çıkarır. |
| 5 | **Global Exception Handling** (`IExceptionHandler`) — tüm try/catch'leri sil | **Yüksek** | Kolay | ~180 satır tekrar siler, anında görünür kazanç. #4 ile birlikte yapılmalı. |
| 6 | **Katman bağımlılıklarını temizle + mimari testler** (NetArchTest): Application→EF, Domain→EF Tools, WebUI→Infrastructure referanslarını kaldır | **Yüksek** | Orta | "Clean Architecture yaptım" iddiasını doğrulanabilir hale getirir. Test olmadan erozyon geri gelir. |
| 7 | **CQRS + MediatR**: servis katmanını Command/Query + Handler'a çevir, feature-based klasör yapısına geç | **Yüksek** | Zor | Middle Man smell'ini bitirir ve #8-#10'un teknik ön koşuludur. Projenin en büyük mimari sıçraması. |
| 8 | **Pipeline Behaviors**: Validation (FluentValidation) + Logging + Transaction | **Yüksek** | Orta | Decorator + CoR pattern'lerinin canlı örneği. Handler'lardan tüm guard clause'ları siler. |
| 9 | **Test altyapısı + gerçek testler**: xUnit'te birleş, FluentAssertions + NSubstitute, domain/handler/architecture testleri, %70+ coverage hedefi | **Yüksek** | Orta | Boş test dosyası, test olmamasından daha kötü sinyaldir. |
| 10 | **Specification Pattern** + `IReadRepository`/`IRepository` ayrımı + `IAggregateRoot` constraint | **Yüksek** | Orta | OCP'yi gerçekten sağlar ve aggregate sınırını tip sistemine yazar. |
| 11 | **Sayfalama + `AsNoTracking` + projection**: `GetAll` endpoint'lerini `PagedResult<T>` döndürecek şekilde değiştir, N+1'leri çöz | **Yüksek** | Kolay | Ölçeklenebilirlik puanını 2'den 7'ye çıkaran tek maddelik en büyük kazanç. |
| 12 | **Domain Events** + `SaveChangesInterceptor` ile dispatch | **Yüksek** | Orta | Observer pattern'in domain seviyesinde uygulanması. #14'ün ön koşulu. |
| 13 | **`AuditableEntityInterceptor` + `TimeProvider`**: `CreatedBy`/`UpdatedBy`/soft-delete merkezileştirme | **Orta** | Kolay | Tek interceptor ile B2 ve B6 hatalarını kapatır, zamanı test edilebilir yapar. |
| 14 | **`IJwtTokenGenerator` + `IIdentityService` + `ICurrentUserService`** soyutlamaları; `AuthController`'ı 4 satıra indir | **Yüksek** | Orta | SRP + DIP'in en net gösterilebilir örneği. Handler'ları `HttpContext`'ten kurtarır. |
| 15 | **Value Object'ler**: `Slug` (`FromTitle` ile Türkçe transliterasyon dahil), `Title`, `Email` + domain sabitleri (`PostRules`) | **Orta** | Orta | Primitive Obsession'ı çözer, "make illegal states unrepresentable" prensibini gösterir. |
| 16 | **CI/CD Pipeline** (`.github/workflows/ci.yml`): build + test + coverage raporu + `dotnet format` + CodeQL + status badge | **Yüksek** | Kolay | `.github/workflows` klasörü zaten var ve boş. README'deki yeşil badge somut bir profesyonellik sinyali. |
| 17 | **Caching** (`ICacheService` + `CachingBehavior` + Domain Event ile invalidation) | **Orta** | Orta | Decorator pattern + "cache invalidation'ı nasıl çözdün?" sorusuna somut cevap. |
| 18 | **Structured Logging (Serilog)** + correlation ID + `UseSerilogRequestLogging` | **Orta** | Kolay | Observability'nin ilk adımı; `LogError(ex, "Error creating post")` seviyesinden çıkış. |
| 19 | **Outbox Pattern** + `BackgroundService` processor | **Orta** | Zor | Dual-write problemini çözer. Distributed systems bilgisinin en güçlü göstergesi. |
| 20 | **Production hazırlığı paketi**: Health Checks (liveness/readiness ayrımı), Rate Limiting (özellikle `/login`), API Versioning, Resilience (Polly retry + circuit breaker), CORS sıkılaştırma, `Dockerfile` + `docker-compose` | **Orta** | Orta | "Bu projeyi production'a alsan neye ihtiyacın olur?" sorusunun tam cevabı. |

### Uygulama Sıralaması Önerisi

| Faz | Maddeler | Süre (tahmini) | Çıktı |
|-----|----------|----------------|-------|
| **Faz 1 — Temizlik** | 1, 2, 3 | 1-2 gün | Repo sunulabilir, kod çalışır durumda |
| **Faz 2 — Mimari Temel** | 4, 5, 6 | 3-4 gün | Result + Exception handling + temiz katmanlar |
| **Faz 3 — Ana Refactoring** | 7, 8, 10 | 1-1.5 hafta | CQRS + Behaviors + Specification — **projenin karakteri burada değişir** |
| **Faz 4 — Kalite** | 9, 11, 13, 16 | 4-5 gün | Testler + performans + CI |
| **Faz 5 — Senior Vitrin** | 12, 14, 15, 17, 18 | 1 hafta | Domain Events + VO + Cache + Logging |
| **Faz 6 — İleri Seviye** | 19, 20 | 4-5 gün | Outbox + production hazırlığı |

> **Not:** Faz 1-3 tamamlandığında proje zaten mülakatta anlatılabilir seviyeye gelir (~6.5/10). Faz 4-5, "iyi" ile "dikkat çekici" arasındaki farkı yaratır (~8/10). Faz 6 opsiyoneldir ama distributed systems pozisyonları için ayırt edicidir.

---

## 8. Mülakat İçin Genel Strateji

Bu proje üzerinden konuşurken en güçlü anlatım **"ne yaptım"** değil, **"neden bu kararı verdim ve alternatifi neydi"** üzerine kurulmalı. Örnekler:

| Soru | Zayıf cevap | Güçlü cevap |
|------|-------------|-------------|
| "Repository pattern neden kullandın?" | "Veri erişimini soyutlamak için." | "Başta generic repository vardı ama her yeni sorgu arayüzü büyütüyordu — OCP ihlaliydi. Specification pattern'e geçtim: yeni sorgu artık yeni bir sınıf, repository'ye dokunmuyorum. Ayrıca `IAggregateRoot` constraint'i ile `Comment` gibi child entity'ler için repository yazılmasını **derleme zamanında** engelledim." |
| "Exception mi Result mı?" | "Result daha modern." | "İkisini ayırdım: beklenen iş kuralı sonuçları (slug çakışması, kayıt bulunamadı) `Result` döndürüyor çünkü bunlar akışın parçası. Gerçekten istisnai durumlar (DB bağlantısı koptu, invariant bozuldu) exception fırlatıyor ve global handler yakalıyor. Kriterim şu: çağıran taraf bu durumu ele almak zorunda mı? Zorundaysa Result." |
| "CQRS neden?" | "Okuma ve yazmayı ayırmak için." | "Asıl motivasyonum pipeline behavior'lardı. Servis katmanı büyüdükçe validation, logging, transaction her metoda kopyalanıyordu. MediatR pipeline'ı ile bunları tek satır kayıtla tüm handler'lara uyguladım. İkincil kazanç okuma tarafını ayırmak oldu: query handler'lar entity'ye hiç uğramadan DTO'ya projekte ediyor, liste endpoint'inde `nvarchar(max)` kolonu çekilmiyor." |
| "Mikroservise geçirir miydin?" | "Evet, daha ölçeklenebilir." | "Hayır. Bu ölçekte modüler monolit doğru tercih. Ama Outbox pattern'i kurdum, yani event'leri ileride bir broker'a taşımam gerekirse uygulama kodunda değişiklik olmayacak — sadece `OutboxProcessor`'ın publish hedefi değişecek. Mimari kararı geri dönülebilir bıraktım." |

---

*Bu doküman `docs/ARCHITECTURE_REVIEW.md` altında saklanır ve refactoring ilerledikçe güncellenmelidir.*
