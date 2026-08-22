# BlogProje

[![CI](https://github.com/emirhanmetin538-ctrl/Blog-Project/actions/workflows/ci.yml/badge.svg)](https://github.com/emirhanmetin538-ctrl/Blog-Project/actions/workflows/ci.yml)

RESTful Blog API built with ASP.NET Core, using JWT authentication, Entity Framework
Core, and SQL Server. Fully containerized with Docker Compose for one-command setup.

.NET 10 üzerinde katmanlı mimari ile geliştirilen blog REST API'si.
JWT kimlik doğrulama, rol bazlı yetkilendirme, EF Core ve soft delete içerir.

## Belgeler

| Belge | İçerik |
|---|---|
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | Katmanlar, bağımlılığın tersine çevrilmesi, bir isteğin uçtan uca yolculuğu, middleware sırası |
| [`docs/adr/`](docs/adr/) | Mimari karar kayıtları — hangi seçenekler değerlendirildi, neden bu karar verildi, hangi olumsuz sonuçlar kabul edildi |
| [`docs/PERFORMANCE.md`](docs/PERFORMANCE.md) | Çıktı önbelleğinin ölçülmüş kazancı, yöntem ve ölçümün sınırları |

## Mimari

| Katman | Sorumluluk |
|---|---|
| `Blog.Domain` | Entity'ler, invariantlar, ortak temel tipler |
| `Blog.Application` | Servis arayüzleri, DTO'lar, persistence soyutlamaları |
| `Blog.Infrastructure` | EF Core, Identity, repository ve Unit of Work implementasyonları |
| `Blog.WebUI` | REST controller'ları, JWT yapılandırması, Swagger |

## Docker ile çalıştırma

Tek gereksinim Docker Desktop. .NET SDK veya SQL Server kurulu olmasına gerek yok.

```bash
cp .env.example .env
docker compose up --build
```

İlk açılışta SQL Server'ın hazır olması ~40 saniye sürer; `api` servisi
healthcheck geçene kadar bekler, ardından migration'ları uygulayıp veritabanını
seed eder.

| Adres | Açıklama |
|---|---|
| http://localhost:5272/swagger | Swagger arayüzü |
| http://localhost:5272/api | API kökü |
| `localhost,1433` | SQL Server (SSMS / Azure Data Studio ile bağlanmak için) |

Seed edilen yönetici hesabı: `admin@blog.com` / `Admin123*`

Durdurmak için `docker compose down`, veritabanını da silmek için
`docker compose down -v`.

## Yerel geliştirme (Docker'sız)

Sırlar `appsettings.json` içinde tutulmuyor; User Secrets ile tanımlayın:

```bash
cd Blog.WebUI
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\MSSQLSERVER01;Database=BlogDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
dotnet user-secrets set "JwtSettings:SecretKey" "en-az-32-byte-uzunlugunda-bir-anahtar-girin-1234567890"
dotnet run
```

Migration'lar uygulama açılışında otomatik uygulanır.

## API uçları

| Metot | Yol | Yetki |
|---|---|---|
| POST | `/api/Auth/register` | Herkes |
| POST | `/api/Auth/login` | Herkes |
| GET | `/api/Post`, `/api/Post/{id}`, `/api/Post/slug/{slug}` | Herkes |
| GET | `/api/Post/latest/{count}`, `/api/Post/category/{categoryId}` | Herkes |
| POST/PUT/DELETE | `/api/Post` | Giriş yapmış kullanıcı |
| GET | `/api/Category`, `/api/Category/{id}`, `/api/Category/ordered/name` | Herkes |
| POST/PUT/DELETE | `/api/Category` | `Admin` |
| GET | `/api/Comment/{id}`, `/api/Comment/post/{postId}` | Herkes |
| POST/PUT/DELETE | `/api/Comment` | Giriş yapmış kullanıcı |
| GET | `/api/Chat/presets` | Herkes |
| POST | `/api/Chat` | Herkes (IP başına 10 istek/dk) |
| GET | `/api/Dashboard` | `Admin` |
| GET | `/health`, `/health/live`, `/health/ready` | Herkes |

`POST /api/Auth/login` ve `/register` IP başına 5 istek/5 dakika ile
sınırlıdır. Sınır aşıldığında `429` ve `Retry-After` başlığı döner.

## Sohbet botu

Sitenin sağ alt köşesindeki widget, blogdaki yazılar hakkındaki soruları
yanıtlar. Yalnızca **okur**: yorum yazma, giriş yapma veya yazı oluşturma gibi
yan etkili hiçbir işlem yapamaz.

Bir soru sırayla üç katmana sunulur, ilk cevap veren kazanır:

| Katman | Ne yapar | Süre | Dil modeli |
|---|---|---|---|
| Hazır sorular | 6 çipin cevabı doğrudan veritabanından gelir. Serbest metin bir çipe denk düşerse (`"en çok okunan"`) yine buradan cevaplanır | ~5 ms | Kullanılmaz |
| Dil modeli | Soruyla ilgili yazılar aranır, bulunanlar bağlam olarak modele verilir | ~7 sn | Kullanılır |
| Yedek | Model kullanılamıyorsa arama sonucu gösterilir | ~20 ms | Kullanılmaz |

Bu yüzden bot, dil modeli hiç yapılandırılmamış olsa bile çalışır ve hiçbir
koşulda hata ekranı göstermez.

### Dil modeli: abonelik, API anahtarı değil

Model erişimi `claude` komut satırı aracı bir alt süreç olarak çalıştırılarak
sağlanır ve makinedeki **Claude aboneliğini** kullanır — API anahtarı istemez,
ek fatura doğurmaz.

Bu güvence koda gömülüdür:

- Alt sürecin ortamından `ANTHROPIC_API_KEY`, `ANTHROPIC_AUTH_TOKEN` ve
  `ANTHROPIC_BASE_URL` silinir. Bunlar tanımlıysa CLI onları abonelik
  oturumuna *tercih eder*, yani ücretli yola geçerdi.
- İlk çağrıdan önce `claude auth status` ile oturumun gerçekten abonelik
  oturumu (`authMethod: claude.ai`) olduğu doğrulanır. Doğrulanamazsa model
  **hiç çağrılmaz**, bot yedek katmanla çalışır.

Güvenlik tarafında `claude` sunucuda çalışan, kabuk yeteneği olan bir ajandır;
üç önlem katmanlı uygulanır: tüm araçlar kapatılır (`--tools ""`), makineye
özel yapılandırma devre dışı bırakılır (`--safe-mode`) ve süreç boş bir çalışma
dizininde başlatılır. Kullanıcı metni komut satırına hiç yazılmaz, yalnızca
stdin ile geçer.

### Çalıştırma

Yerelde ek kurulum gerekmez; `claude` kuruluysa ve giriş yapılmışsa bot
kendiliğinden devreye girer:

```bash
dotnet run --project Blog.WebUI
```

Docker imajında `claude` **kurulu değildir**, bu yüzden `docker compose up` ile
bot dil modeli olmadan (hazır sorular + arama ile) çalışır. Açmak için imaja
Node.js ve `@anthropic-ai/claude-code` eklenmeli, `claude setup-token` ile
üretilen değer `.env` içinde `CLAUDE_CODE_OAUTH_TOKEN` olarak tanımlanmalı ve
`CLAUDE_ENABLED=true` yapılmalıdır.

Ayarlar `appsettings.json` içindeki `Claude` bölümündedir (model, zaman aşımı,
eşzamanlılık, süreç başına harcama tavanı).

## Görünürlük

Her istek bir korelasyon kimliği alır. Kimlik üç yerde birden bulunur:
yanıt başlığında (`X-Correlation-Id`), o isteğin ürettiği her log satırında
ve her hata gövdesinde (`correlationId` alanı). Yani kullanıcının ekranında
gördüğü değer, doğrudan log'da aranabilen anahtardır.

```bash
curl -i http://localhost:5272/api/Post/999999
# X-Correlation-Id: 0HNO0G438OUBG
# {"status":404, ..., "correlationId":"0HNO0G438OUBG"}
```

İstemci kendi kimliğini gönderirse korunur, böylece istek birden fazla
servisten geçtiğinde zincir kopmaz.

Sağlık uçları ikiye ayrılmıştır: `/health/live` bağımlılıklara **bakmaz**
(veritabanı geçici olarak erişilemez diye sağlıklı bir süreci öldürmek zarar
verir), `/health/ready` veritabanına bakar ve "trafik gönderme" der.

## Test

```bash
dotnet test
```

| Proje | Kapsam | Süre |
|---|---|---|
| `Blog.UnitTests` (64) | İş kuralları: sahiplik/yetkilendirme, slug üretimi, sayfalama sınır değerleri | ~0,2 sn |
| `Blog.IntegrationTests` (24) | Uygulamanın tamamı bellekte ayağa kalkar; gerçek middleware zinciri, gerçek JWT doğrulaması | ~6 sn |

Entegrasyon testleri SQL Server yerine bellekte bir SQLite kullanır. Bu bir
ödündür ve açıkça kabul edilir: SQL üretimi veya SQL Server'a özgü davranış
doğrulanmaz. Doğrulanan şey, bir HTTP isteği geldiğinde kimlik doğrulama,
yetkilendirme ve iş kurallarının **birlikte** doğru çalışıp çalışmadığıdır.

En kritik senaryo: iki ayrı kullanıcı gerçekten kayıt olur, gerçekten token
alır ve biri diğerinin yazısını değiştirmeye çalışır — beklenen sonuç `403`
ve yazının değişmeden kalması.

`postman/test.json` dosyası Postman Collection Runner'ın "Test data file"
alanında kullanılmak üzere 5 iterasyonluk veri içerir.
