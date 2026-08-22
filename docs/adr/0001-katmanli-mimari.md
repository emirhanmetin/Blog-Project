# ADR-0001 — Katmanlı mimari, CQRS değil

**Durum:** Kabul edildi · **Tarih:** Ağustos 2026

## Bağlam

Proje dört katmana bölünecek şekilde başladı ama ilk halinde sınırlar
sızdırıyordu: `Blog.Application` dışarıya `Post` entity'sini döndürüyor,
`Blog.Infrastructure` uygulama servislerini DI'a kaydediyor, `Blog.WebUI`
`UserManager` ve `ApplicationUser` tiplerini doğrudan kullanıyordu. Yani
klasörler katmanlıydı, kod değildi.

Düzeltme sırasında asıl soru şuydu: sınırları sıkılaştırmakla yetinmek mi,
yoksa MediatR + CQRS'e geçmek mi?

## Seçenekler

**A. Katmanlı mimariyi olduğu gibi bırakmak.** Sızıntılarla yaşamak. En ucuz
seçenek, ama sızıntının bir maliyeti vardı: `Blog.WebUI` `UserManager`'a
bağımlı olduğu için sunum katmanı test edilemiyordu ve iş kuralı ile HTTP
ayrımı yoktu.

**B. Sınırları sıkılaştırmak.** Entity'leri DTO'nun arkasına almak, her
katmanın kendi DI kayıtlarını yapması, `ICurrentUser` / `IIdentityService`
gibi soyutlamalarla `Blog.Application`'ı çerçeveden koparmak.

**C. MediatR + CQRS.** Her işlem bir `Command`/`Query` ve bir `Handler`.
Pipeline behavior'larla doğrulama, loglama ve yetkilendirme çapraz kesitleri.

## Karar

**B seçildi.**

## Gerekçe

CQRS'in çözdüğü asıl problem, okuma ve yazma yollarının **farklı ölçekleme
ve farklı model** ihtiyacıdır. Bu projede öyle bir ihtiyaç yok: okumalar da
yazmalar da aynı üç tabloya bakıyor, aynı DTO'ları kullanıyor ve okuma
tarafında ayrı bir projeksiyon modeline gerek duyacak kadar karmaşık bir
sorgu bulunmuyor.

MediatR eklemek bu projede şunu üretirdi: her servis metodu için iki ek dosya
(`UpdatePostCommand`, `UpdatePostCommandHandler`), ve `PostService`'in
yaptığını yapan ama araya bir dispatcher koyan bir dolaylılık. Kazanç,
"handler'lar birbirini tanımaz" — ki `PostService` de zaten tanımıyor.

Asıl kırmızı çizgi şuydu: **elde üç gün vardı ve testler henüz sahteydi.**
Çalışan bir mimariyi test kapsamı sıfırken sökmek, ölçülemeyen bir risk almak
demekti. Aynı süre gerçek testler yazmaya harcandığında elde ölçülebilir bir
kazanç kaldı: 83 test.

## Sonuçlar

**İyi:**
- `Blog.Application` çerçeveden bağımsız; iş kuralları bir web uygulaması
  olmadan test edilebiliyor (64 birim testi bunu kullanıyor).
- `Blog.WebUI` `DbContext` veya `UserManager` görmüyor.
- Veritabanı sağlayıcısını değiştirmek `Blog.Application`'a dokunmuyor.

**Kötü / kabul edilen:**
- Servisler büyüdükçe `PostService` gibi sınıflar şişebilir. Bugün ~250 satır;
  400'ü aştığında bölünmeleri gerekecek.
- Çapraz kesitler (loglama, doğrulama) MediatR pipeline'ı gibi tek bir yerden
  yönetilmiyor; middleware ve filtre kullanılıyor.

**Ne zaman gözden geçirilmeli:** Okuma tarafı yazma tarafından belirgin şekilde
ayrışırsa (raporlama, arama motoru, ayrı okuma veritabanı) veya bir servis
sınıfı makul boyutu aşarsa.
