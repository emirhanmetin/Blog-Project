# ADR-0005 — Kayıtlar silinmez, işaretlenir

**Durum:** Kabul edildi · **Tarih:** Ağustos 2026

## Bağlam

`DELETE /api/Post/42` çağrıldığında satırın veritabanından fiziksel olarak
kaldırılması mı, yoksa "silindi" olarak işaretlenmesi mi gerekir?

## Karar

**İşaretlenir.** `BaseEntity.IsDeleted` alanı ve `MarkAsDeleted()` metodu tüm
entity'lerde ortaktır. Sorgular EF Core'un global query filter'ı ile
işaretlenmiş kayıtları otomatik olarak dışarıda bırakır.

## Gerekçe

**1. Yorumlar yazılara bağlı.** Bir yazı fiziksel olarak silinseydi, ya
altındaki tüm yorumlar cascade ile giderdi ya da yetim kalırdı. İşaretleme
her ikisini de önler: yazı görünmez olur, ilişki bozulmaz.

**2. Silme bir kullanıcı hatasıdır — sıklıkla.** Yanlışlıkla silinen bir
yazının geri getirilmesi, işaretleme ile tek bir `UPDATE`'tir. Fiziksel silme
ile yedekten dönmeyi gerektirir.

**3. Görüntülenme sayaçları ve istatistikler.** Silinmiş bir yazının geçmiş
verisi, toplam istatistikler hesaplanırken hâlâ anlamlı olabilir.

## Sonuçlar

**İyi:**
- Geri alınabilir. Yorum-yazı ilişkisi bozulmaz.
- `IsDeleted` filtresi tek bir yerde (query filter), her sorguda
  tekrarlanmıyor — unutulması mümkün değil.

**Kötü / kabul edilen:**
- **Tablolar sınırsız büyür.** Silinen kayıtlar hiç temizlenmiyor. Gerçek bir
  üründe belirli bir süre sonra kalıcı silen bir arka plan işi gerekirdi; bu
  projede yok ve bilinen bir eksiktir.
- **Benzersizlik kısıtları zorlaşır — ve bu bir hataya yol açtı.** Silinmiş
  bir yazının slug'ı tabloda durur ve `Slug` sütunundaki benzersiz indeks
  filtresizdir, yani onu da kapsar. `SlugExistsAsync` global query filter
  yüzünden silinmiş yazıyı göremediği için "slug boş" diyor, ardından INSERT
  indeksi ihlal edip 500 üretiyordu: *bir yazıyı silip aynı başlıkla yenisini
  açmak uygulamayı kırıyordu.* Bu ADR yazılırken fark edildi,
  `IgnoreQueryFilters()` ile düzeltildi ve `SlugUniquenessTests` ile teste
  bağlandı. Slug artık kalıcı olarak rezerve kalır — indekse filtre ekleyip
  slug'ı yeniden kullanılabilir yapmak, eski bağlantıların sessizce başka bir
  içeriğe gitmesi demek olurdu.
- **Kişisel veri silme talebi (KVKK/GDPR) karşılanmaz.** "Sil" demek gerçekten
  silmek anlamına gelmediği için, bir kullanıcı verisinin kalıcı olarak
  kaldırılması ayrı bir mekanizma gerektirir. Bu proje kişisel veri
  saklamadığı ölçüde sorun değil, ama gerçek bir üründe ele alınmalıdır.

**Ne zaman gözden geçirilmeli:** Tablo boyutu sorun olduğunda (temizleme işi
eklenir) veya kişisel veri saklanmaya başlandığında (kalıcı silme yolu
eklenir).
