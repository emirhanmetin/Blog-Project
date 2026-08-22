# ADR-0003 — Sahiplik kontrolü servis katmanında

**Durum:** Kabul edildi · **Tarih:** Ağustos 2026

## Bağlam

Projenin ilk sürümünde yazı güncelleme ve silme uçları yalnızca
`[Authorize]` ile korunuyordu. Bu, gerçek bir güvenlik açığıydı:

```
PUT /api/Post/42     ← geçerli bir token taşıyan HERKES
DELETE /api/Post/42  ← geçerli bir token taşıyan HERKES
```

`[Authorize]` "kim olduğunu biliyorum" der. "Bu kaydı değiştirmeye hakkın var"
demek ayrı bir karardır ve hiç verilmiyordu. OWASP bunu *Broken Object Level
Authorization* (BOLA) olarak sınıflandırır ve API güvenlik listesinde birinci
sıradadır.

Açık kapatılacaktı; soru **nerede** kapatılacağıydı.

## Seçenekler

**A. Controller içinde.** Action, kaydı çeker, `User.FindFirst(...)` ile
kimliği karşılaştırır, uymuyorsa `Forbid()` döner.

**B. Yetkilendirme politikası + `IAuthorizationHandler`.** ASP.NET Core'un
kaynak tabanlı yetkilendirmesi (`IAuthorizationService.AuthorizeAsync(user,
resource, policy)`).

**C. Servis katmanında.** `PostService.UpdateAsync` kuralı kendi içinde
uygular ve ihlalde `ForbiddenAccessException` fırlatır.

## Karar

**C seçildi.**

## Gerekçe

A seçeneğinin sorunu, kuralın **girişe** bağlanmasıdır. Bugün tek giriş HTTP;
yarın bir arka plan işi, bir toplu içe aktarma aracı veya bir gRPC ucu aynı
servisi çağırdığında kural devreye girmez. Kural, korumak istediği işlemin
yanında durmalıdır — ondan bir katman uzakta değil.

B seçeneği doğru bir ASP.NET Core deseni ve daha büyük bir projede tercih
edilirdi. Burada seçilmemesinin sebebi aynı: `IAuthorizationService`
`Microsoft.AspNetCore.Authorization` paketine aittir ve kuralı oraya koymak,
`Blog.Application`'ı web çerçevesine bağlardı (bkz. ADR-0001). Ayrıca kaydı
çekme işi yine controller'da kalır, yani sorgu ile yetki kararı ayrı yerlerde
durur.

C seçeneğinin somut kazancı: kural, veritabanına yazan koddan **önce** ve onunla
aynı dosyada çalışır. Test edilmesi bir web sunucusu gerektirmez.

## Kuralın kendisi

| İşlem | Kim yapabilir |
|---|---|
| Yazıyı güncelle / sil | Sahibi, Admin |
| Yorumu **düzenle** | Sahibi, Admin |
| Yorumu **sil** | Sahibi, Admin, **yazının sahibi** |

Son satır kasıtlıdır ve moderasyon içindir: bir yazar kendi yazısının altındaki
istenmeyen yorumu temizleyebilmelidir. Ama silmek ile düzenlemek aynı şey
değildir — yazı sahibi başkasının sözünü **değiştiremez**. Bu ayrım
`CommentServiceAuthorizationTests` içinde ayrı ayrı teste bağlanmıştır.

## Uygulama detayı

Yazar kimliği hiçbir zaman istek gövdesinden okunmaz. `CreatePostDTO` içinde
`AuthorId` alanı **yoktur**; kimlik `ICurrentUser`'dan gelir. Böylece başkası
adına içerik üretmek mümkün değildir. Bu da testlidir.

## Sonuçlar

**İyi:**
- Kural, girişten bağımsız. Yeni bir uç eklemek onu atlamaz.
- Bir web sunucusu olmadan test edilebiliyor (12 birim testi).
- HTTP'ye çeviri tek yerde: `ForbiddenAccessException` → 403 + ProblemDetails.

**Kötü / kabul edilen:**
- Kural akış kontrolü için istisna kullanıyor. İstisnalar pahalıdır, ama bu
  yol hatalı isteklerin yoludur; sıcak yol değildir.
- Aynı `IsOwnerOrAdmin` mantığı iki serviste tekrarlanıyor. Üçüncü bir yerde
  gerekirse ortak bir tipe çıkarılmalı.

**Ne zaman gözden geçirilmeli:** Yetkilendirme kuralları rol ve sahiplikten
daha karmaşık hale gelirse (takım bazlı izinler, taslak/yayın durumları),
kuralların ayrı bir politika nesnesine taşınması gerekir.
