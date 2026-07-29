# BlogProje

[![CI](https://github.com/emirhanmetin538-ctrl/Blog-Project/actions/workflows/ci.yml/badge.svg)](https://github.com/emirhanmetin538-ctrl/Blog-Project/actions/workflows/ci.yml)

RESTful Blog API built with ASP.NET Core, using JWT authentication, Entity Framework
Core, and SQL Server. Fully containerized with Docker Compose for one-command setup.

.NET 10 üzerinde katmanlı mimari ile geliştirilen blog REST API'si.
JWT kimlik doğrulama, rol bazlı yetkilendirme, EF Core ve soft delete içerir.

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

## Test

`postman/test.json` dosyası Postman Collection Runner'ın "Test data file"
alanında kullanılmak üzere 5 iterasyonluk veri içerir.

## Mimari inceleme

Projenin SOLID, tasarım desenleri ve Clean Architecture açısından ayrıntılı
değerlendirmesi ve yol haritası: [`docs/ARCHITECTURE_REVIEW.md`](docs/ARCHITECTURE_REVIEW.md)

Kurulum ve çalıştırma adımlarının ayrıntılı anlatımı: [`docs/KURULUM.md`](docs/KURULUM.md)
