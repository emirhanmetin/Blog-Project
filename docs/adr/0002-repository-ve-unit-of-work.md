# ADR-0002 — Repository + Unit of Work

**Durum:** Kabul edildi · **Tarih:** Ağustos 2026

## Bağlam

`DbContext` zaten bir Unit of Work'tür ve `DbSet<T>` zaten bir repository'dir.
Bunların üzerine bir katman daha koymak, yaygın olarak "gereksiz soyutlama"
diye eleştirilir ve bu eleştiri çoğu zaman haklıdır.

Yine de `IUnitOfWork` ve `IPostRepository` gibi arayüzler tanımlandı. Bu
kararın gerekçelendirilmesi gerekiyor.

## Seçenekler

**A. `DbContext`'i doğrudan `Blog.Application` içinde kullanmak.** En az kod.
Ama `Blog.Application`'ın `Microsoft.EntityFrameworkCore` paketine bağımlı
olması demek — yani ADR-0001'de kurulan sınırın ilk günden delinmesi.

**B. Repository + Unit of Work soyutlaması.** `Blog.Application` yalnızca
arayüzleri tanır, EF Core `Blog.Infrastructure`'da kalır.

**C. Generic repository ile yetinmek** (`IRepository<T>`, başka bir şey yok).
Sorgular `IQueryable` döndürerek dışarı açılır.

## Karar

**B seçildi.** `IRepository<T>` ortak işlemler için var, ama her entity'nin
kendi arayüzü sorguları isimlendiriyor (`GetBySlugAsync`, `GetPagedAsync`,
`GetCommentCountsAsync`).

## Gerekçe

C seçeneği (`IQueryable` döndürmek) soyutlamayı sahte hale getirir: çağıran
taraf `IQueryable` üzerinde LINQ yazdığı anda EF Core'un çeviri kurallarına
bağımlı olur, sadece derleme bağımlılığı gizlenmiş olur. Soyutlama varmış gibi
görünüp olmamak, hiç olmamaktan kötüdür.

İsimlendirilmiş sorgular ise iki somut şey kazandırdı:

**1. Performans sorunları görünür oldu.** `GetCommentCountsAsync` ve
`GetPostCountsAsync` arayüzde tek bir metot olarak durduğu için "bu tek
sorguda mı dönüyor?" sorusunun cevabı tek bir yerdedir. Önceki sürümde kategori
listesi her kategori için `Include(c => c.Posts)` yapıp bellekte `.Count`
alıyordu — klasik N+1. Sorgu repository'ye taşındığında sorun görünür hale
geldi ve tek sorguya indirildi.

**2. Testler mümkün oldu.** 64 birim testinin tamamı `IUnitOfWork` ve
repository arayüzlerini NSubstitute ile taklit ederek çalışıyor. `DbContext`
doğrudan kullanılsaydı, sahiplik kurallarını test etmek için ya gerçek bir
veritabanı ya da EF InMemory sağlayıcısı gerekirdi — ikisi de bir *iş kuralı*
testini bir *altyapı* testine dönüştürürdü.

## Not: `IUnitOfWork` neden `IDisposable` değil

`UnitOfWork` altındaki `DbContext`'i **dispose etmez**. Context'in yaşam
döngüsü DI konteynerine aittir (scoped). Sahibi olunmayan bir kaynağı dispose
etmek, aynı scope'ta sonradan çalışacak kodun elinden context'i almaktır —
projenin ilk sürümündeki gerçek bir hataydı.

## Sonuçlar

**İyi:** `Blog.Application` EF Core'a bağımlı değil; iş kuralları veritabanı
olmadan test edilebiliyor; sorgular tek yerde ve N+1 gibi sorunlar görünür.

**Kötü / kabul edilen:** Yeni bir sorgu eklemek iki dosyaya dokunmayı
gerektiriyor (arayüz + gerçekleşme). Bu, soyutlamanın doğrudan bedeli.

**Ne zaman gözden geçirilmeli:** Arayüzler yalnızca EF Core'a geçiş yapan ince
sarmalayıcılara dönüşürse ve isimlendirilmiş sorgu sayısı bakımı zorlaştırırsa.
