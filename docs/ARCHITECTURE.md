# Mimari

Bu belge projenin nasıl bölündüğünü, bağımlılıkların hangi yöne aktığını ve
bir isteğin uçtan uca ne yaşadığını anlatır. Kararların **neden** böyle
verildiği ayrı belgelerde: [`docs/adr/`](adr/).

## Katmanlar

```mermaid
graph TD
    WebUI["<b>Blog.WebUI</b><br/>Controller · JWT yapılandırması · Middleware<br/>Hız sınırı · Önbellek · wwwroot arayüzü"]
    Infra["<b>Blog.Infrastructure</b><br/>EF Core · Repository · Identity<br/>JWT üretimi · Claude CLI istemcisi"]
    App["<b>Blog.Application</b><br/>Servisler · DTO'lar · Soyutlamalar<br/>İş kuralları · Yetkilendirme"]
    Domain["<b>Blog.Domain</b><br/>Entity'ler · Invariantlar<br/>SlugGenerator"]

    WebUI --> App
    WebUI --> Infra
    Infra --> App
    Infra --> Domain
    App --> Domain
```

Okunacak tek kural şudur: **oklar hep içeri bakar.** `Blog.Domain` hiçbir
şeye bağımlı değildir; `Blog.Application` yalnızca `Blog.Domain`'i tanır.
`Blog.Infrastructure` ve `Blog.WebUI` dışta durur ve içeriye bağımlıdır.

Bunun pratik sonucu: *bir iş kuralını değiştirmek için veritabanını bilmek
gerekmez, veritabanını değiştirmek için iş kuralını bilmek gerekmez.*
`PostService` içindeki sahiplik kuralı EF Core'un varlığından habersizdir;
SQL Server'ın yerine PostgreSQL koymak `Blog.Application` içinde tek satır
değiştirmez.

| Katman | Sorumluluk | Neyi bilmez |
|---|---|---|
| `Blog.Domain` | Entity'ler ve değişmezleri. `Post.SetTitle` boş başlığı reddeder — bu kural veritabanından da API'den de bağımsızdır. | Hiçbir şeyi. Referansı yok. |
| `Blog.Application` | İş kuralları, yetkilendirme, DTO'lar, persistence ve kimlik **soyutlamaları**. | EF Core, SQL, HTTP, ASP.NET Core Identity. |
| `Blog.Infrastructure` | O soyutlamaların gerçekleşmesi: EF Core, repository'ler, Identity, JWT üretimi, Claude CLI. | Controller'ları, HTTP'yi. |
| `Blog.WebUI` | HTTP: controller'lar, middleware zinciri, hız sınırı, önbellek, arayüz. | `DbContext`, `UserManager`, imzalama anahtarı. |

### Bağımlılığın tersine çevrilmesi somut olarak

`Blog.Application` "kim istekte bulunuyor" sorusunu sormak zorunda ama
`HttpContext`'i tanımıyor. Çözüm, arayüzün **ihtiyaç duyan** katmanda,
gerçekleşmesinin **bilen** katmanda durması:

| Arayüz (nerede tanımlı) | Gerçekleşmesi (nerede) | Neden orada |
|---|---|---|
| `ICurrentUser` — `Application` | `CurrentUser` — **WebUI** | "İstek" kavramının sahibi sunum katmanıdır. |
| `IUnitOfWork`, `IPostRepository` — `Application` | `UnitOfWork`, `PostRepository` — `Infrastructure` | Kalıcılık bir altyapı ayrıntısıdır. |
| `IIdentityService` — `Application` | `IdentityService` — `Infrastructure` | `UserManager` ve JWT üretimi dışarıda kalmalı. |
| `IChatCompletionClient` — `Application` | `ClaudeCliChatClient` / `UnavailableChatClient` — `Infrastructure` | Dil modeline nasıl erişildiği iş kuralı değildir. |

`Program.cs` yalnızca bunları birleştirir. Her katman kendi kayıtlarından
sorumludur (`AddApplication()`, `AddInfrastructure()`); bileşim kökünde
`DbContext` veya imzalama anahtarı görünmez.

## Bir isteğin yolculuğu

Örnek: **bir kullanıcı başkasının yazısını güncellemeye çalışıyor.**

```mermaid
sequenceDiagram
    participant C as İstemci
    participant M as Middleware zinciri
    participant Ct as PostController
    participant S as PostService
    participant R as PostRepository
    participant DB as SQL Server

    C->>M: PUT /api/Post/42 (Bearer token)
    Note over M: Korelasyon kimliği atanır
    Note over M: JWT doğrulanır → kimlik var
    M->>Ct: [Authorize] geçti
    Ct->>S: UpdateAsync(42, dto)
    S->>R: GetByIdAsync(42)
    R->>DB: SELECT
    DB-->>R: Post (AuthorId = "ayşe")
    R-->>S: Post
    Note over S: ICurrentUser.UserId = "mehmet"<br/>Sahibi değil, Admin de değil
    S-->>Ct: ForbiddenAccessException
    Ct-->>M: (yakalanmaz, yukarı çıkar)
    Note over M: GlobalExceptionHandler<br/>403 + ProblemDetails + correlationId
    M-->>C: 403 application/problem+json
```

Bu akışta iki nokta özellikle önemlidir:

**1. `[Authorize]` yetmez.** O nitelik yalnızca "kim olduğunu biliyorum" der.
"Bunu yapmaya hakkın var" demek ayrı bir karardır ve `PostService` içinde
verilir. Önceki sürümde bu ikinci karar hiç verilmiyordu — giriş yapan herkes
başkasının yazısını silebiliyordu (OWASP: *Broken Object Level Authorization*).
Kural şimdi hem birim hem entegrasyon testiyle kilitli.

**2. Controller hata yakalamaz.** İstisna middleware'e kadar çıkar ve tek bir
yerde HTTP karşılığına çevrilir. Önceki sürümde her action kendi `try/catch`
bloğunda aynı dönüşümü tekrarlıyordu.

## Hata yönetimi

`Blog.Application` HTTP bilmez, bu yüzden başarısızlığı kendi tipleriyle
ifade eder. Çeviri tek bir yerde yapılır (`GlobalExceptionHandler`):

| Application istisnası | HTTP | Anlamı |
|---|---|---|
| `NotFoundException` | 404 | Kayıt yok |
| `ForbiddenAccessException` | 403 | Kimlik var, yetki yok |
| `ConflictException` | 409 | Mevcut durumla çakışma |
| `ArgumentException` | 400 | Domain invariantı veya girdi doğrulaması |
| `OperationCanceledException` | 499 | İstemci bağlantıyı kesti |
| diğer | 500 | Beklenmeyen — tam istisna loglanır, istemciye sızdırılmaz |

Her yanıt gövdesi `application/problem+json` (RFC 9457) ve her biri
`correlationId` taşır.

## Middleware sırası

Sıra keyfi değil; her adımın neden orada olduğu `Program.cs` içinde
yorumlanmıştır. Özet:

```
CorrelationId  →  SerilogRequestLogging  →  ExceptionHandler  →  StatusCodePages
   →  (HSTS/HTTPS)  →  Swagger  →  StaticFiles  →  Routing
   →  CORS  →  RateLimiter  →  OutputCache  →  Authentication  →  Authorization
   →  Controllers / HealthChecks / SPA fallback
```

- **Korelasyon kimliği en başta**: altındaki her şeyin ürettiği log satırı
  kimliği taşısın, istisna işleyicisi dahil.
- **Hız sınırı, kimlik doğrulamadan önce**: reddedilecek bir isteğe token
  doğrulama maliyeti ödenmesin.
- **Önbellek, kimlik doğrulamadan önce**: önbellekten karşılanan istek
  altındaki hiçbir middleware'i meşgul etmesin.

## Sohbet botu

Üç katmanlı ve **ilk cevap veren kazanır**:

```mermaid
graph LR
    Q[Soru] --> P{Hazır soruya<br/>denk mi?}
    P -->|evet| DB[(Veritabanı)]
    DB --> A[Cevap ~5 ms]
    P -->|hayır| L{Dil modeli<br/>kullanılabilir mi?}
    L -->|evet| M[İlgili yazılar aranır<br/>bağlam olarak verilir]
    M --> A2[Cevap ~7 sn]
    L -->|hayır| F[Arama sonucu gösterilir]
    F --> A3[Cevap ~20 ms]
```

Tasarımın amacı, dil modelinin **isteğe bağlı** olmasıdır: model hiç
yapılandırılmamış olsa bile bot çalışır ve hiçbir koşulda hata ekranı
göstermez. Gerekçesi [ADR-0004](adr/0004-dil-modeline-abonelikle-erisim.md)
içinde.

## Test stratejisi

| Katman | Ne doğrular | Nasıl |
|---|---|---|
| `Blog.UnitTests` (64) | İş kuralları: sahiplik/yetkilendirme, slug üretimi, sayfalama sınırları | Servis doğrudan kurulur, bağımlılıklar NSubstitute ile taklit edilir |
| `Blog.IntegrationTests` (19) | Kimlik doğrulama + yetkilendirme + iş kuralları **birlikte** | `WebApplicationFactory` ile tüm uygulama bellekte ayağa kalkar |

Ayrım kasıtlıdır: birim testi kuralın doğru **yazıldığını**, entegrasyon testi
kuralın gerçek bir HTTP isteğinde **işlediğini** gösterir. Kapatılan güvenlik
açığı tam olarak bu ikisinin arasındaki boşlukta yaşıyordu.

Ayrıntılar ve entegrasyon testlerinin veritabanı ödünü: [`README.md#test`](../README.md#test).

## Kararlar

| ADR | Konu |
|---|---|
| [0001](adr/0001-katmanli-mimari.md) | Neden katmanlı mimari, neden CQRS değil |
| [0002](adr/0002-repository-ve-unit-of-work.md) | Repository + Unit of Work — EF Core zaten bunu sunarken |
| [0003](adr/0003-yetkilendirme-servis-katmaninda.md) | Sahiplik kontrolü neden controller'da değil servis katmanında |
| [0004](adr/0004-dil-modeline-abonelikle-erisim.md) | Dil modeline API anahtarıyla değil abonelikle erişim |
| [0005](adr/0005-soft-delete.md) | Kayıtların silinmek yerine işaretlenmesi |
