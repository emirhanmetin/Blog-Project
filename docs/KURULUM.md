# BlogProje — Kurulum ve Çalıştırma Rehberi

## 1. Bu proje nedir

.NET 10 üzerinde katmanlı mimari ile geliştirilmiş bir blog REST API'sidir. JWT kimlik doğrulama, rol bazlı yetkilendirme, Entity Framework Core ve soft delete içerir.

Projeyi çalıştırmanın iki yolu var. Aralarındaki fark şudur:

| | Yöntem A — Docker | Yöntem B — Yerel |
|---|---|---|
| Kurulması gereken | Yalnızca Docker Desktop | .NET 10 SDK + SQL Server |
| Veritabanı | Container içinde otomatik kurulur | Kendi SQL Server örneğin |
| Hazırlık süresi | Tek komut | Birkaç adım yapılandırma |
| Kime uygun | Projeyi **denemek** isteyen herkes | Kod **geliştiren** kişi |

Projeyi ilk kez çalıştırıyorsan veya birine göstereceksen **Yöntem A**'yı kullan.

---

## 2. Yöntem A — Docker ile çalıştırma

### Adım 1: Docker Desktop'ı başlat

Docker Desktop'ın açık ve çalışır durumda olması gerekir. Kapalıyken komutlar şu hatayı verir:

```
error during connect: open //./pipe/dockerDesktopLinuxEngine: The system cannot find the file specified.
```

Bu hatayı görürsen Docker Desktop'ı başlat ve simgesi yeşile dönene kadar bekle.

### Adım 2: Depoyu klonla

```bash
git clone https://github.com/emirhanmetin538-ctrl/Blog-Project.git
```

```bash
cd Blog-Project
```

### Adım 3: Ortam değişkenlerini oluştur

Depoda `.env.example` adında örnek bir dosya var. Bunu `.env` olarak kopyala:

```bash
cp .env.example .env
```

Windows'ta PowerShell kullanıyorsan:

```bash
Copy-Item .env.example .env
```

Dosyanın içinde iki değer bulunur:

| Değişken | Açıklama |
|---|---|
| `MSSQL_SA_PASSWORD` | SQL Server yönetici parolası. En az 8 karakter, büyük harf, küçük harf, rakam ve sembol içermelidir. Kural sağlanmazsa SQL Server container'ı **hata mesajı vermeden** başlamaz. |
| `JWT_SECRET_KEY` | Token imzalama anahtarı. En az 32 byte olmalıdır, aksi halde uygulama açılışta durur. |

Örnek dosyadaki değerler yerel deneme için yeterlidir; değiştirmeden de çalışır.

> **Önemli:** `.env` dosyası parola içerir, asla paylaşma veya commit etme.

### Adım 4: Ayağa kaldır

```bash
docker compose up --build
```

İlk çalıştırmada Docker, .NET ve SQL Server imajlarını indirir; bu birkaç dakika sürebilir. Sonraki çalıştırmalar çok daha hızlıdır.

Arka planda çalıştırmak istersen `-d` ekle:

```bash
docker compose up -d
```

### Adım 5: Ne olduğunu anla

Sırasıyla şunlar gerçekleşir:

1. SQL Server container'ı başlar. Hazır olması yaklaşık **40 saniye** sürer.
2. API container'ı, SQL Server'ın sağlık kontrolünü geçmesini bekler. Bu yüzden hemen başlamaz — bu normaldir.
3. API açılırken veritabanı migration'larını otomatik uygular ve yönetici hesabını oluşturur.
4. Loglarda şu satırları görürsün:

```
Applying database migrations...
Database migration and seeding completed.
Now listening on: http://[::]:8080
```

### Adım 6: Doğrula

| Adres | Ne için |
|---|---|
| http://localhost:5272/swagger | Swagger arayüzü — tarayıcıdan istek atmak için |
| http://localhost:5272/api/Post | API'nin kendisi |
| `localhost,1433` | SQL Server (SSMS veya Azure Data Studio ile bağlanmak için) |

Servislerin durumunu görmek için:

```bash
docker compose ps
```

`sqlserver` servisinin durumu **healthy**, `api` servisinin durumu **Up** olmalıdır.

### Durdurma

```bash
docker compose down
```

Veritabanını da tamamen silmek istersen:

```bash
docker compose down -v
```

Bu komut kalıcı veriyi siler; bir sonraki açılışta migration ve seed sıfırdan çalışır.

---

## 3. Yöntem B — Yerel geliştirme ortamı

Kod üzerinde çalışacaksan bu yöntemi kullan.

### Adım 1: Gereksinimler

- .NET 10 SDK
- SQL Server (LocalDB, Express veya tam sürüm)

### Adım 2: Sırları tanımla

Bağlantı dizesi ve JWT anahtarı **`appsettings.json` içinde tutulmaz** — bu bilinçli bir güvenlik tercihidir. Bunun yerine .NET'in User Secrets mekanizması kullanılır.

Proje klasöründe:

```bash
cd Blog.WebUI
```

Bağlantı dizesini tanımla (kendi SQL Server örnek adını yaz):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\MSSQLSERVER01;Database=BlogDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

JWT anahtarını tanımla (en az 32 karakter):

```bash
dotnet user-secrets set "JwtSettings:SecretKey" "buraya-en-az-32-karakter-uzunlugunda-bir-anahtar-yaz"
```

Tanımlı sırları görmek için:

```bash
dotnet user-secrets list
```

> User Secrets dosyası proje klasöründe değil, kullanıcı profilinde saklanır. Bu yüzden yanlışlıkla commit edilmesi mümkün değildir.

### Adım 3: Çalıştır

```bash
dotnet run
```

Migration'lar açılışta otomatik uygulanır; ayrıca `dotnet ef database update` çalıştırmana gerek yoktur.

Visual Studio kullanıyorsan `Blog.WebUI` projesini başlangıç projesi yapıp F5'e basman yeterlidir.

---

## 4. API'yi test etme

### 4.1 Swagger ile (en kolay yol)

Hiçbir ek araç gerektirmez.

1. http://localhost:5272/swagger adresini aç.
2. `POST /api/Auth/login` bölümünü genişlet, **Try it out** düğmesine bas.
3. Gövdeye şunu yaz ve **Execute** de:

```json
{
  "email": "admin@blog.com",
  "password": "Admin123*"
}
```

4. Yanıttaki `token` değerini kopyala (tırnaklar hariç).
5. Sayfanın sağ üstündeki **Authorize** düğmesine bas, token'ı yapıştır ve onayla.
6. Artık yetki gerektiren uçları da (POST, PUT, DELETE) çağırabilirsin.

### 4.2 Postman ile

Koleksiyonu elle oluşturmana gerek yok. Postman, API tanımını doğrudan içe aktarabilir:

**Import → Link** ve şu adresi gir:

```
http://localhost:5272/swagger/v1/swagger.json
```

Postman tüm endpoint'leri otomatik oluşturur. Sonrasında:

1. `POST /api/Auth/login` isteğini çalıştır, dönen `token` değerini kopyala.
2. Koleksiyonun **Authorization** sekmesinde tür olarak **Bearer Token** seç ve token'ı yapıştır. Koleksiyon seviyesinde tanımlarsan tüm istekler bunu miras alır.

Depodaki `postman/test.json` dosyası, Postman Collection Runner'ın **Test data file** alanında kullanılmak üzere 5 iterasyonluk hazır veri içerir. Bu dosyanın işe yaraması için isteklerin `{{categoryName}}` gibi değişkenler kullanacak şekilde düzenlenmiş olması gerekir.

---

## 5. Hazır gelen hesap ve roller

Uygulama ilk açıldığında bir yönetici hesabı otomatik oluşturulur:

| Alan | Değer |
|---|---|
| E-posta | `admin@blog.com` |
| Parola | `Admin123*` |
| Rol | `Admin` |

Yeni kayıt olan kullanıcılara otomatik olarak `Member` rolü verilir.

Yetki kuralları:

| İşlem | Gereken yetki |
|---|---|
| Gönderi ve kategori listeleme, okuma | Yetki gerekmez |
| Kategori oluşturma, güncelleme, silme | `Admin` rolü |
| Gönderi ve yorum oluşturma, güncelleme, silme | Giriş yapmış olmak |

---

## 6. Sık karşılaşılan sorunlar

**Port 5272 zaten kullanılıyor**

En sık karşılaşılan sorun budur. Visual Studio'dan çalıştırdığın uygulama ile Docker container'ı aynı portu paylaşamaz. Belirtisi: container çalışıyor görünmesine rağmen istekler beklenmedik sonuçlar döndürür.

Çözüm: Visual Studio'daki uygulamayı durdur. Ya da `docker-compose.yml` dosyasında port eşlemesini değiştir:

```yaml
ports:
  - "5273:8080"
```

Hangi uygulamanın portu tuttuğunu görmek için PowerShell'de:

```bash
Get-Process -Id (Get-NetTCPConnection -LocalPort 5272 -State Listen).OwningProcess
```

**"Connection string not found" hatası**

Yerel çalıştırmada User Secrets tanımlanmamış demektir. Bölüm 3, Adım 2'yi uygula.

**SQL Server container'ı sürekli yeniden başlıyor**

Neredeyse her zaman parola kuralından kaynaklanır. `.env` dosyasındaki `MSSQL_SA_PASSWORD` değeri en az 8 karakter olmalı ve büyük harf, küçük harf, rakam ile sembol içermelidir. Logları görmek için:

```bash
docker compose logs sqlserver
```

**API container'ı başlamıyor**

SQL Server'ın hazır olmasını bekliyor olabilir; ilk açılışta 40 saniyeye kadar normaldir. Devam ederse:

```bash
docker compose logs api
```

**Postman'de 401 Unauthorized**

Üç olası sebep: token süresi dolmuş (varsayılan 60 dakika), `Bearer ` ön eki eksik, ya da token bir sunucudan alınıp diğerine gönderiliyor. Docker container'ı ile yerel uygulama **farklı JWT anahtarları** kullanır; birinden alınan token diğerinde geçersizdir.

**Değişikliklerim container'a yansımıyor**

`docker compose up` tek başına imajı yeniden derlemez. `--build` eklemelisin:

```bash
docker compose up --build
```

---

## 7. Faydalı komutlar

| Komut | Ne yapar |
|---|---|
| `docker compose up -d` | Arka planda başlatır |
| `docker compose up --build` | Kodu yeniden derleyip başlatır |
| `docker compose ps` | Servislerin durumunu gösterir |
| `docker compose logs -f api` | API loglarını canlı izler |
| `docker compose down` | Durdurur, veriyi korur |
| `docker compose down -v` | Durdurur ve veritabanını siler |
| `dotnet run` | Yerel olarak çalıştırır |
| `dotnet user-secrets list` | Tanımlı sırları listeler |

---

## 8. Projeyi başkalarıyla paylaşma

Karşı tarafa yalnızca depo adresini vermen yeterlidir. Onların .NET veya SQL Server kurmasına gerek yoktur; Docker Desktop tek gereksinimdir.

Gönderebileceğin hazır metin:

> Blog API projem: https://github.com/emirhanmetin538-ctrl/Blog-Project
>
> Çalıştırmak için sadece Docker Desktop yeterli:
> `git clone` → `cd Blog-Project` → `cp .env.example .env` → `docker compose up`
>
> Sonra http://localhost:5272/swagger adresini aç.
> Giriş bilgileri: admin@blog.com / Admin123*
> Önce /api/Auth/login çağır, dönen token'ı sağ üstteki Authorize düğmesine yapıştır.

Projenin mimari değerlendirmesi ve geliştirme yol haritası için `docs/ARCHITECTURE_REVIEW.md` dosyasına bakabilirsin.
