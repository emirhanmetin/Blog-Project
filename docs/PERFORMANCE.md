# Performans ölçümü

Ana sayfanın açtığı uçlara çıktı önbelleği eklendi. Bu belge kazancın ne
kadar olduğunu ve nasıl ölçüldüğünü kaydeder — "hızlandırdım" demek ile
"8,66 ms'den 2,47 ms'ye indi" demek arasındaki fark, ikinci cümlenin
doğrulanabilir olmasıdır.

## Sonuç

60 istek, öncesinde 5 istek ısınma. Değerler **ortanca** yanıt süresidir.

| Uç | Önbelleksiz | Önbellekli | Kazanç |
|---|---:|---:|---:|
| `GET /api/Post?page=1&pageSize=9` | 8,66 ms | 2,47 ms | **3,5×** |
| `GET /api/Post/popular/5` | 6,28 ms | 2,35 ms | **2,7×** |
| `GET /api/Post/latest/5` | 6,54 ms | 2,10 ms | **3,1×** |
| `GET /api/Post/featured` | 4,93 ms | 2,16 ms | **2,3×** |

Kuyruk daha da belirgin iyileşiyor — sayfalanmış liste ucunda p95:

| Ölçüt | Önbelleksiz | Önbellekli |
|---|---:|---:|
| ortanca | 8,66 ms | 2,47 ms |
| ortalama | 9,00 ms | 2,67 ms |
| p95 | 13,81 ms | 4,31 ms |

p95'in ortancadan daha çok iyileşmesi beklenen bir sonuçtur: önbellekten
karşılanan istek veritabanına hiç gitmediği için, yavaş isteklere sebep olan
değişkenliğin (bağlantı havuzu, sorgu planı, disk) tamamı devre dışı kalır.

## Ölçüm koşulları

| | |
|---|---|
| Tarih | 22 Ağustos 2026 |
| Veritabanı | SQL Server (yerel `MSSQLSERVER01`), `BlogDb_Perf` |
| Veri | 24 yazı, seed edilmiş demo içeriği |
| Ortam | `ASPNETCORE_ENVIRONMENT=Production`, Release değil Debug derlemesi |
| İstemci | Aynı makine (`localhost`), ağ gecikmesi yok |
| Önbellek ömrü | 30 saniye (`Caching:PublicListsSeconds`) |

## Yöntem

Önbellek `Caching:PublicListsSeconds` ayarıyla açılıp kapatılabilir; `0`
değeri önbelleği tamamen devre dışı bırakır. Aynı derleme iki kez, yalnızca
bu ayar değiştirilerek çalıştırıldı:

```bash
# Önbelleksiz
Caching__PublicListsSeconds=0 dotnet run --project Blog.WebUI --no-launch-profile

# Önbellekli
Caching__PublicListsSeconds=30 dotnet run --project Blog.WebUI --no-launch-profile
```

Bu ayarın varlığı yalnızca ölçüm için değildir: bir olay anında "bayat veri mi
görüyoruz" sorusunu yeniden dağıtım yapmadan cevaplamayı sağlar.

## Bu sayıların söylemediği

Ölçümün sınırları açıkça belirtilmelidir, aksi halde sayı olduğundan fazlasını
iddia eder:

- **Tek makine, tek kullanıcı.** Eşzamanlı yük altında kazanç daha büyük olur,
  çünkü önbellekten karşılanan istekler veritabanı bağlantı havuzunu hiç
  meşgul etmez — ama bu ölçülmedi.
- **24 kayıt az.** Veri büyüdükçe önbelleksiz süre artar, önbellekli süre
  yaklaşık sabit kalır; yani orandaki fark açılır.
- **Ağ yok.** Gerçek bir dağıtımda her iki sütuna da ağ gecikmesi eklenir ve
  oransal kazanç azalır. Mutlak kazanç (≈6 ms) korunur.
- **Debug derlemesi.** Release'te iki sütun da bir miktar düşer.

## Doğruluk: önbellek neyi bozmadı

Çıktı önbelleğinin bu projede tehlikeli bir tarafı var: `PostDTO` kullanıcıya
özel bir alan taşıyor — `CanEdit`. Yanıtlar tüm ziyaretçiler arasında
paylaşılan tek bir kutuya konsaydı, bir yazarın "bunu düzenleyebilirsin"
bilgisi başkasına gösterilirdi.

İki koruma birlikte kullanılıyor: ASP.NET Core'un varsayılan çıktı önbelleği
kimliği doğrulanmış istekleri zaten önbelleğe almaz, ve buna ek olarak yanıt
kullanıcı kimliğine göre ayrıştırılıyor. Her ikisi de
`Blog.WebUI/Caching/OutputCachePolicies.cs` içinde belgelenmiştir ve
davranış `ObservabilityAndCachingTests` içinde teste bağlanmıştır.

Ayrıca süreli önbellek tek başına yeterli değildir: bir yazı oluşturulduğunda
etiket tabanlı temizleme çalışır, aksi halde yazar kendi yazısını
oluşturduktan sonra otuz saniye boyunca listede göremezdi. Bu da testlidir.

## Tekrarlamak için

```bash
pwsh ./scripts/bench.ps1 -BaseUrl http://localhost:5390 -N 60
```
