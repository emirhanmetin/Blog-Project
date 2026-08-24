namespace Blog.Infrastructure.Persistence;

/// <summary>
/// Gosterim icerigi. Ayri bir dosyada tutuluyor ki seeder mantigi metin
/// yigini arasinda kaybolmasin.
/// </summary>
internal static class DemoContent
{
    public static readonly DemoCategory[] Categories =
    [
        new("Yazılım Geliştirme", "Temiz kod, mimari desenler ve günlük geliştirme pratikleri.", "code"),
        new("Teknoloji", "Sektörden haberler, araçlar ve teknoloji üzerine değerlendirmeler.", "chip"),
        new("Veritabanı", "Sorgu optimizasyonu, modelleme ve veri yönetimi.", "database"),
        new("Mobil Uygulama", "Android, iOS ve çapraz platform geliştirme.", "mobile"),
        new("Kariyer", "Mülakat hazırlığı, öğrenme yolları ve profesyonel gelişim.", "briefcase"),
        new("DevOps ve Bulut", "CI/CD, konteynerleştirme ve bulut altyapısı.", "cloud"),
        new("Siber Güvenlik", "Güvenlik açıkları, savunma pratikleri ve güvenli tasarım.", "shield"),
        new("Yapay Zeka", "Dil modelleri, makine öğrenmesi ve pratik uygulamalar.", "sparkles")
    ];

    public static readonly DemoPost[] Posts =
    [
        new(
            "Clean Architecture ile Modern .NET Core Uygulamaları",
            "Modern yazılım geliştirme dünyasında sürdürülebilir, test edilebilir ve ölçeklenebilir uygulamalar için Clean Architecture yaklaşımı vazgeçilmez bir yöntemdir.",
            """
            Clean Architecture, Robert C. Martin'in ortaya koyduğu ve bağımlılıkların daima içeri doğru baktığı bir katmanlama yaklaşımıdır. Temel fikir basittir: iş kuralları, onları çalıştıran teknolojiden habersiz olmalıdır.

            ## Katmanlar

            **Domain** en içteki katmandır. Entity'ler ve iş kuralları burada yaşar. Bu katmanın hiçbir dış paketi tanımaması gerekir; bir ORM referansı bile buraya sızmamalıdır. Böylece kural derleyici tarafından korunur, yorum satırıyla değil.

            **Application** kullanım senaryolarını tanımlar. Veritabanına, dosya sistemine veya e-posta sağlayıcısına ihtiyaç duyduğunda bunu somut bir sınıfla değil, bir arayüzle ifade eder. Bu arayüzlerin implementasyonu dışarıdadır.

            **Infrastructure** bu arayüzleri karşılar: EF Core, Identity, SMTP, dosya depolama. Burada değişiklik yapmak iç katmanları etkilemez.

            **Presentation** ise HTTP, JSON ve durum kodlarıyla ilgilenir. İş kuralı içermez.

            ## Pratikte ne kazandırır

            Bağımlılık yönü doğru olduğunda, veritabanını değiştirmek Application katmanında tek satır değişiklik gerektirmez. Daha önemlisi: iş kurallarını bir web sunucusu ayağa kaldırmadan test edebilirsiniz.

            Sık yapılan hata, katman klasörleri oluşturup bağımlılık kuralını uygulamamaktır. Application katmanı Domain entity'si döndürüyorsa, sunum katmanı Domain'in iç yapısına bağlanmış demektir. DTO kullanmak bu sızıntıyı keser.
            """,
            "Yazılım Geliştirme", 8, 1248, IsFeatured: true, ImageUrl: "https://images.unsplash.com/photo-1498050108023-c5249f4df085?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Java Stream API ile Veri İşleme Teknikleri",
            "Java'nın güçlü Stream API'si ile koleksiyonlar üzerinde nasıl daha etkili ve fonksiyonel işlemler gerçekleştirebileceğinizi öğrenin.",
            """
            Stream API, Java 8 ile gelen ve koleksiyon işlemlerini bildirimsel bir biçimde yazmayı sağlayan bir araçtır. Döngü yazmak yerine ne istediğinizi tarif edersiniz.

            ## Temel işlemler

            `filter`, `map` ve `collect` üçlüsü işlerin çoğunu görür. Bir listeyi süzüp dönüştürüp yeniden toplamak tek bir zincirde ifade edilir.

            ## Ara ve sonlandırıcı işlemler

            Stream işlemleri tembeldir. `filter` ve `map` gibi ara işlemler, sonlandırıcı bir işlem çağrılana kadar hiçbir şey yapmaz. Bu sayede gereksiz hesaplama yapılmaz.

            ## Dikkat edilmesi gerekenler

            Paralel stream'ler her zaman hızlı değildir. Küçük koleksiyonlarda iş parçacığı yönetiminin maliyeti kazancı aşar. Ayrıca stream'ler tek kullanımlıktır; tüketilen bir stream yeniden kullanılamaz.
            """,
            "Yazılım Geliştirme", 10, 892, ImageUrl: "https://images.unsplash.com/photo-1461749280684-dccba630e2f6?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Android Jetpack Compose ile Modern UI Tasarımı",
            "Kotlin ve Jetpack Compose kullanarak modern, performanslı ve kullanıcı dostu Android uygulamaları geliştirme teknikleri.",
            """
            Jetpack Compose, Android arayüz geliştirmeyi XML tabanlı yaklaşımdan bildirimsel bir modele taşır. Arayüzü tarif edersiniz, Compose güncellemeyi üstlenir.

            ## Composable fonksiyonlar

            Her arayüz parçası `@Composable` işaretli bir fonksiyondur. Bu fonksiyonlar durum değiştiğinde yeniden çalışır ve yalnızca değişen kısımlar yeniden çizilir.

            ## Durum yönetimi

            `remember` ve `mutableStateOf` ikilisi yerel durumu tutar. Durumu yukarı taşımak (state hoisting), bileşenleri yeniden kullanılabilir ve test edilebilir kılar.

            ## Performans

            Gereksiz yeniden çizimden kaçınmak için listelerde `key` kullanın ve ağır hesaplamaları `remember` içine alın.
            """,
            "Mobil Uygulama", 12, 1120, ImageUrl: "https://images.unsplash.com/photo-1544383835-bda2bc66a55d?auto=format&fit=crop&w=1200&q=70"),

        new(
            "SQL'de Temel Sorgu Teknikleri",
            "Veritabanı yönetiminde en çok kullanılan SQL sorgularını ve performans ipuçlarını bu yazıda inceleyebilirsiniz.",
            """
            İyi yazılmış bir sorgu, iyi yapılandırılmış bir indeksten sonra performansın en büyük belirleyicisidir.

            ## JOIN türleri

            `INNER JOIN` yalnızca eşleşen satırları getirir. `LEFT JOIN` sol tablodaki tüm satırları korur. Yanlış JOIN türü seçmek sessizce eksik veri döndürür; bu, patlayan bir hatadan daha tehlikelidir.

            ## Indeks kullanımını bozan kalıplar

            Sorgunun WHERE tarafında sütuna fonksiyon uygulamak indeksi devre dışı bırakır. `WHERE LOWER(name) = 'ali'` yazmak yerine harf duyarsız bir harmanlama kullanmak tablo taramasını önler.

            ## N+1 problemi

            Bir liste çekip her eleman için ayrı sorgu atmak, veri büyüdükçe doğrusal olarak yavaşlar. Toplu sorgu veya JOIN ile tek seferde çözmek doğru yaklaşımdır.
            """,
            "Veritabanı", 14, 764, ImageUrl: "https://images.unsplash.com/photo-1558494949-ef010cbdcc31?auto=format&fit=crop&w=1200&q=70"),

        new(
            "REST API Tasarımında Sık Yapılan Hatalar",
            "Durum kodlarının yanlış kullanımından sürümleme stratejilerine kadar, üretime çıkmadan önce düzeltilmesi gereken tasarım hataları.",
            """
            Bir API'nin sözleşmesi, onu kullanan herkesin bağımlı olduğu bir taahhüttür. Yanlış başlangıç kararlarını sonradan düzeltmek pahalıdır.

            ## Durum kodlarını doğru kullanın

            Doğrulama hatasına 500 dönmek en sık görülen hatadır. 400 istemcinin isteği hatalı demektir, 500 sunucunun hatası. İkisini karıştırmak izlemeyi imkânsız kılar.

            Kimlik doğrulama ile yetkilendirme de karıştırılır: 401 "kim olduğunu bilmiyorum", 403 "kim olduğunu biliyorum ama izin yok" anlamına gelir.

            ## Hata gövdesini standartlaştırın

            RFC 9457 (ProblemDetails) hata yanıtları için hazır bir biçim tanımlar. Her uçta farklı bir JSON şekli döndürmek, istemci tarafında tahmin yürütmeye zorlar.

            ## Sınırsız liste döndürmeyin

            Sayfalama olmadan bir liste ucu, veri küçükken sorunsuz görünür ve üretimde çöker.
            """,
            "Yazılım Geliştirme", 16, 1043, ImageUrl: "https://images.unsplash.com/photo-1555949963-aa79dcee981c?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Docker ile Geliştirme Ortamını Standartlaştırmak",
            "\"Bende çalışıyordu\" cümlesini ekibinizden kaldırmanın en pratik yolu: her şeyi tek komutla ayağa kalkan bir ortama taşımak.",
            """
            Yeni bir geliştiricinin projeyi ayağa kaldırması yarım gün sürüyorsa, bu bir dokümantasyon sorunu değil bir ortam sorunudur.

            ## Çok aşamalı derleme

            Derleme araçlarını çalışma zamanı imajına taşımak, imaj boyutunu gereksiz yere büyütür ve saldırı yüzeyini artırır. Derlemeyi SDK imajında yapıp yalnızca çıktıyı runtime imajına kopyalamak doğru yaklaşımdır.

            ## Katman önbelleği

            Önce proje dosyalarını kopyalayıp bağımlılıkları geri yüklemek, kaynak kod değiştiğinde bu adımın önbellekten gelmesini sağlar. Derleme süresi ciddi biçimde kısalır.

            ## Sağlık kontrolleri

            Veritabanı hazır olmadan uygulamayı başlatmak, ilk isteklerde hataya yol açar. `depends_on` ile `condition: service_healthy` bunu çözer.
            """,
            "Teknoloji", 18, 655, ImageUrl: "https://images.unsplash.com/photo-1526374965328-7f61d4dc18c5?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Entity Framework Core'da Performans İpuçları",
            "AsNoTracking, projeksiyon ve toplu sorgu gibi küçük değişikliklerle sorgu sürelerini nasıl ciddi biçimde düşürebileceğinizi görün.",
            """
            EF Core hızlıdır; yavaşlık genellikle ondan değil, ona nasıl sorulduğundan kaynaklanır.

            ## Değişiklik takibini kapatın

            Salt okuma sorgularında `AsNoTracking()` kullanmak, EF'in her nesne için anlık görüntü tutmasını engeller. Büyük listelerde fark belirgindir.

            ## Yalnızca ihtiyacınız olan sütunları çekin

            Liste ekranında yazının tam içeriğine ihtiyacınız yoksa onu çekmeyin. Projeksiyon (`Select`) ile dönen veri miktarını küçültmek, hem veritabanı hem ağ yükünü azaltır.

            ## Toplu sayım

            Her satır için ayrı bir sayım sorgusu atmak yerine `GroupBy` ile tek sorguda sözlük oluşturmak, N+1'i kökünden çözer.

            ## Doğru indeks

            Sıralama ve filtreleme yaptığınız sütunlarda indeks olmalıdır. Filtreli indeksler, soft delete kullanan tablolarda indeks boyutunu küçük tutar.
            """,
            "Veritabanı", 21, 587, ImageUrl: "https://images.unsplash.com/photo-1517180102446-f3ece451e9d8?auto=format&fit=crop&w=1200&q=70"),

        new(
            "JWT ile Kimlik Doğrulama: Doğru Bilinen Yanlışlar",
            "Token'ı localStorage'da saklamak, süresiz token üretmek ve iptal mekanizması kurmamak gibi yaygın hatalar ve çözümleri.",
            """
            JWT yaygın olduğu kadar yanlış kullanılan bir araçtır. Doğru kullanıldığında sade, yanlış kullanıldığında sessizce güvensizdir.

            ## Token bir sır taşımaz

            JWT'nin gövdesi şifreli değil, yalnızca imzalıdır. Base64 çözen herkes içeriğini okuyabilir. Hassas veriyi token'a koymayın.

            ## Süre ve iptal

            Uzun ömürlü token'lar iptal edilemez. Kısa ömürlü erişim token'ı ve ayrı bir yenileme token'ı kullanmak, çalınan bir token'ın kullanım penceresini daraltır.

            ## Yetkilendirmeyi unutmayın

            Geçerli bir token, isteği yapanın kim olduğunu söyler; ne yapabileceğini söylemez. Bir kaynağı güncelleme ucunda kaynağın sahibini kontrol etmiyorsanız, giriş yapmış herkes herkesin verisini değiştirebilir. Bu, OWASP API listesinin bir numaralı açığıdır.
            """,
            "Yazılım Geliştirme", 24, 934, ImageUrl: "https://images.unsplash.com/photo-1550439062-609e1531270e?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Yazılım Mülakatlarına Hazırlanma Rehberi",
            "Teknik mülakat sürecinde nelerin ölçüldüğünü ve hazırlığınızı hangi konulara yoğunlaştırmanız gerektiğini anlatan pratik bir rehber.",
            """
            Teknik mülakat, bildiklerinizden çok nasıl düşündüğünüzü ölçer.

            ## Temelleri ihmal etmeyin

            Veri yapıları ve karmaşıklık analizi, hemen her mülakatın ortak paydasıdır. Bir çözümün neden O(n log n) olduğunu açıklayabilmek, çözümü ezberlemekten değerlidir.

            ## Kendi projenizi savunun

            Portföyünüzdeki bir projeyi anlatırken "ne yaptım" değil "neden böyle yaptım" ve "maliyeti neydi" sorularına hazır olun. Kendi kodunuzun zayıf yönlerini söyleyebilmek, güçlü bir sinyaldir.

            ## Bilmediğinizi söyleyin

            Uydurmak, bilmemekten çok daha kötü bir izlenim bırakır. "Bilmiyorum ama şöyle araştırırdım" cevabı çoğu zaman kabul görür.
            """,
            "Kariyer", 27, 1502, ImageUrl: "https://images.unsplash.com/photo-1573164713988-8665fc963095?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Kotlin Coroutines ile Asenkron Programlama",
            "Callback karmaşasından kurtulup okunabilir asenkron kod yazmanın yolu: coroutine yapıları, scope yönetimi ve hata ele alma.",
            """
            Coroutine'ler, asenkron kodu senkron kod gibi okunur hale getirir.

            ## suspend fonksiyonlar

            `suspend` işaretli bir fonksiyon, iş parçacığını bloke etmeden duraklayabilir. Bu, ana iş parçacığını meşgul etmeden ağ isteği yapmayı mümkün kılar.

            ## Scope ve yaşam döngüsü

            Her coroutine bir scope içinde çalışır. Android'de `viewModelScope` kullanmak, ekran yok edildiğinde işlerin otomatik iptal edilmesini sağlar. Scope yönetmemek sızıntıya yol açar.

            ## Hata yönetimi

            `try/catch` coroutine içinde beklendiği gibi çalışır. Ancak çocuk coroutine'lerdeki hatalar üst scope'u iptal edebilir; `SupervisorJob` bu davranışı değiştirir.
            """,
            "Mobil Uygulama", 30, 612, ImageUrl: "https://images.unsplash.com/photo-1581091226825-a6a2a5aee158?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Yapay Zekâ Araçlarının Geliştirici Verimliliğine Etkisi",
            "Kod tamamlama araçlarının gerçekte ne kadar hızlandırdığı, nerede yanılttığı ve ekip pratiklerini nasıl değiştirmesi gerektiği üzerine.",
            """
            Yapay zekâ destekli araçlar günlük geliştirme akışının bir parçası hâline geldi. Faydası gerçek, ama sınırları da öyle.

            ## Nerede hızlandırır

            Tekrarlayan kod, test iskeleti, dönüşüm fonksiyonları ve bilinen kalıplar. Bu alanlarda kazanç belirgindir.

            ## Nerede yanıltır

            Az bilinen kütüphanelerde, güncel olmayan API'lerde ve iş kuralı gerektiren yerlerde üretilen kod ikna edici görünür ama yanlış olabilir. İnceleme yükü azalmaz, yer değiştirir.

            ## Ekip pratiği

            Üretilen kodu anlamadan birleştirmek teknik borcu hızlandırır. Kural basit: savunamayacağınız kodu göndermeyin.
            """,
            "Teknoloji", 33, 478, ImageUrl: "https://images.unsplash.com/photo-1451187580459-43490279c0fa?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Birim Testi Yazmaya Nereden Başlamalı",
            "Test yazmayı erteleyenler için: hangi testin değerli olduğunu ayırt etmek ve anlamlı bir kapsama ulaşmak.",
            """
            Test sayısı bir hedef değildir. Değerli olan, kırıldığında size gerçek bir şey söyleyen testtir.

            ## Önce iş kurallarını test edin

            En yüksek getiri, karar veren kodu test etmektedir: doğrulamalar, hesaplamalar, yetkilendirme kuralları. Getter/setter testleri kapsama yüzdesini büyütür, güveni büyütmez.

            ## Test isimleri belgedir

            `Delete_WhenUserIsNotAuthor_ReturnsForbidden` gibi bir isim, ne beklendiğini tek satırda anlatır. Test listesi böylece davranış dokümantasyonuna dönüşür.

            ## Sahte nesneleri abartmayın

            Her bağımlılığı taklit etmek testi kırılgan yapar. Gerçek nesneyi kullanmak mümkünse kullanın; taklit, dış dünyaya çıkan sınırlar içindir.

            ## Regresyonu kilitleyin

            Bulduğunuz her hata için önce onu yakalayan bir test yazın. Böylece aynı hata ikinci kez üretime çıkmaz.
            """,
            "Yazılım Geliştirme", 36, 723, ImageUrl: "https://images.unsplash.com/photo-1504384308090-c894fdcc538d?auto=format&fit=crop&w=1200&q=70"),

        new(
            "SOLID Prensipleri: Kod Kokularını Erken Yakalamak",
            "Beş harfin arkasındaki asıl fikir kural ezberlemek değil, değişimin nereden geleceğini tahmin edip kodu ona hazırlamaktır.",
            """
            SOLID, beş ayrı prensibin baş harflerinden oluşur ama hepsi tek bir soruyu sorar: bu kod değiştiğinde nereleri kırar?

            ## Tek sorumluluk

            Bir sınıfın değişmesi için tek bir sebep olmalıdır. "Faturayı hesaplayan, PDF'e basan ve e-posta atan" sınıf üç ayrı sebeple değişir; üçünden biri bozulduğunda diğer ikisi de risk altındadır.

            ## Açık/kapalı

            Yeni davranış eklerken mevcut kodu değiştirmek zorunda kalıyorsanız, her yeni özellik eski özellikleri tekrar test etmeyi gerektirir. Genişletmeye açık, değiştirmeye kapalı tasarım bu maliyeti düşürür.

            ## Bağımlılığın tersine çevrilmesi

            En çok karşılığı olan prensip budur. Üst seviye iş kuralları, alt seviye ayrıntılara değil soyutlamalara bağlanır. Bir servis `SqlUserRepository` yerine `IUserRepository` istediğinde, veritabanını değiştirmek iş kurallarına dokunmaz.

            ## Ne zaman abartılır

            SOLID bir hedef değil araçtır. Üç satırlık bir yardımcı sınıf için arayüz üretmek, okunabilirliği artırmaz; yalnızca dosya sayısını artırır. Prensipleri değişmesi muhtemel yerlerde uygulayın.
            """,
            "Yazılım Geliştirme", 2, 1310, ImageUrl: "https://images.unsplash.com/photo-1517694712202-14dd9538aa97?auto=format&fit=crop&w=1200&q=70"),

        new(
            "N+1 Sorgu Problemi ve Çözümleri",
            "Listeleme ekranı yerelde hızlı, üretimde çok yavaş çalışıyorsa suçlu büyük ihtimalle görünmeyen yüzlerce küçük sorgudur.",
            """
            N+1, bir listeyi çekmek için bir sorgu, ardından listedeki her kayıt için birer sorgu daha çalıştırılmasıdır. Yirmi kayıt için yirmi bir sorgu olur; bin kayıt için bin bir.

            ## Nasıl fark edilir

            Kod tarafında görünmez, çünkü her sorgu masum bir özellik erişimi gibi durur: `post.Category.Name`. Sorgu günlüğünü açtığınızda aynı sorgunun parametresi değişerek tekrarlandığını görürsünüz.

            ## Çözüm: veriyi birlikte getirin

            Entity Framework Core'da `Include` ile ilişkili veri aynı sorguda gelir. Yalnızca birkaç alan gerekiyorsa `Select` ile projeksiyon yapmak daha iyidir: hem tek sorgu olur hem de gereksiz sütun taşınmaz.

            ## Sayım tuzağı

            Her kaydın yorum sayısını göstermek için koleksiyonu belleğe çekip saymak da bir N+1 türüdür. Sayımı veritabanına yaptırın; sonuç tek bir tamsayı olarak gelsin.

            ## Erken yakalamak

            Bu hata küçük veriyle görünmez, üretimde ortaya çıkar. Geliştirme ortamında sorgu günlüğünü açık tutmak, sorunu haftalar önce yakalatır.
            """,
            "Veritabanı", 4, 976, ImageUrl: "https://images.unsplash.com/photo-1526379095098-d400fd0bf935?auto=format&fit=crop&w=1200&q=70"),

        new(
            "GitHub Actions ile CI/CD Boru Hattı Kurmak",
            "Her push'ta derlenen ve test edilen bir proje, \"bende çalışıyordu\" tartışmalarını kaynağında bitirir.",
            """
            Sürekli entegrasyon, kodun her değişiklikte otomatik olarak derlenip test edilmesidir. GitHub Actions bunu depo içinde bir YAML dosyasıyla yapar.

            ## En küçük anlamlı boru hattı

            Üç adım yeter: kodu çek, bağımlılıkları geri yükle, derle ve testleri çalıştır. Bu kadarı bile bozuk bir birleştirmenin ana dala girmesini engeller.

            ## Dal koruması olmadan yarım kalır

            Boru hattı yeşil yanmayan bir isteği birleştirmeyi engellemiyorsa, yalnızca bir uyarı sistemidir. Ana dalı koruyup "kontroller geçmeden birleştirilemez" kuralını açmak, işi gerçek bir kapıya dönüştürür.

            ## Sırlar depoya girmez

            Bağlantı dizeleri ve anahtarlar depo sırlarında tutulur, iş akışına ortam değişkeni olarak aktarılır. YAML dosyasına yazılan bir sır, geçmişten silinse bile sızmış sayılır.

            ## Süreyi kısa tutun

            On dakikayı aşan bir boru hattı, geliştiricinin sonucu beklemeyi bırakmasına yol açar. Bağımlılık önbelleği ve paralel işler bu süreyi genelde yarıya indirir.
            """,
            "Teknoloji", 5, 843, ImageUrl: "https://images.unsplash.com/photo-1556155092-490a1ba16284?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Redis ile Önbellekleme Stratejileri",
            "Önbellek eklemek kolaydır; zor olan, verinin ne zaman bayatladığına karar vermektir.",
            """
            Redis, veriyi bellekte tutan bir anahtar-değer deposudur. Milisaniyenin altında yanıt verir, ama asıl mesele hızı değil, neyi ne kadar süre saklayacağınızdır.

            ## Cache-aside

            En yaygın desen budur: uygulama önce önbelleğe bakar, bulamazsa veritabanından okur ve yazar. Basit ve öngörülebilirdir; okuma ağırlıklı yüklerde en iyi getiriyi verir.

            ## Geçersiz kılma

            Önbelleğin en zor kısmı silmektir. Veri değiştiğinde ilgili anahtarları düşürmezseniz kullanıcı eski veriyi görür. İki yaklaşım vardır: yazma anında silmek veya kısa bir yaşam süresi verip bayatlamayı kabul etmek.

            ## Ne önbelleğe alınmaz

            Kullanıcıya özel ve sık değişen veriler genelde iyi aday değildir. Kategori listesi gibi herkes için aynı olan ve nadiren değişen veriler en yüksek getiriyi sağlar.

            ## Çökme senaryosu

            Önbellek erişilemez olduğunda uygulama çalışmaya devam etmelidir. Redis'e yapılan çağrı hata verdiğinde doğrudan veritabanına düşmek, sistemi tek bir bileşene bağımlı olmaktan kurtarır.
            """,
            "Teknoloji", 6, 1187, ImageUrl: "https://images.unsplash.com/photo-1580894732444-8ecded7900cd?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Bağımlılık Enjeksiyonu: Ne Zaman Gerekli, Ne Zaman Fazla",
            "DI bir kütüphane meselesi değil tasarım meselesidir; asıl soru hangi bağımlılığın dışarıdan verilmesi gerektiğidir.",
            """
            Bağımlılık enjeksiyonu, bir sınıfın ihtiyaç duyduğu nesneleri kendisinin üretmek yerine dışarıdan almasıdır. Amaç, sınıfı somut bir uygulamaya çivilememektir.

            ## Yaşam süreleri

            ASP.NET Core üç seçenek sunar. `Scoped` istek boyunca yaşar ve veritabanı bağlamı için doğrudur. `Singleton` uygulama boyunca tektir; durum tutuyorsa iş parçacığı güvenliği sizin sorumluluğunuzdur. `Transient` her istendiğinde yenidir.

            ## En sık yapılan hata

            `Scoped` bir servisi `Singleton` bir servise enjekte etmek. Bu, istek boyunca yaşaması gereken nesnenin uygulama boyunca hayatta kalmasına yol açar ve teşhisi zor hatalar üretir.

            ## Her şey arayüz olmak zorunda değil

            Yalnızca tek bir uygulaması olan ve değişmesi beklenmeyen bir yardımcı sınıf için arayüz üretmek soyutlama değil gürültüdür. Arayüz, sınırların üzerinde anlamlıdır: veritabanı, dosya sistemi, dış servis.

            ## Servis konumlandırıcıdan kaçının

            Bağımlılığı kurucu metotta istemek yerine kapsayıcıdan çekmek, sınıfın gerçek ihtiyaçlarını gizler. Kurucu metot imzası bir belgedir; uzuyorsa sınıfın çok iş yaptığını söylüyordur.
            """,
            "Yazılım Geliştirme", 9, 705, ImageUrl: "https://images.unsplash.com/photo-1542831371-29b0f74f9713?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Index Tasarımı: Ne Zaman Fayda, Ne Zaman Yük",
            "Index okumayı hızlandırır ama yazmayı yavaşlatır ve yer kaplar. Her sütuna index atmak çözüm değil, ertelenmiş bir sorundur.",
            """
            Index, veritabanının satırları taramadan bulmasını sağlayan sıralı bir yapıdır. Doğru kurulduğunda saniyelerce süren bir sorguyu milisaniyeye indirir.

            ## Sütun sırası önemlidir

            Birleşik bir index'te sütunların sırası, hangi sorguların ondan faydalanacağını belirler. `(KategoriId, YayinTarihi)` index'i kategoriye göre filtreleyen sorguya yarar; yalnızca tarihe göre filtreleyene yaramaz.

            ## Kapsayan index

            Sorgunun ihtiyaç duyduğu tüm sütunlar index'te varsa veritabanı tabloya hiç gitmez. Bu, listeleme ekranlarında en büyük kazancı sağlayan tekniktir.

            ## Bedeli

            Her index, her ekleme ve güncellemede ayrıca güncellenir. Yazma ağırlıklı bir tabloda gereksiz index'ler doğrudan yavaşlama demektir. Ayrıca disk ve yedek boyutunu büyütürler.

            ## LIKE tuzağı

            Baştaki joker karakter (`'%kelime%'`) index kullanımını engeller ve tam tarama yapar. Metin içinde arama gerekiyorsa doğru araç tam metin aramasıdır.

            ## Ölçmeden eklemeyin

            Sorgu planına bakmadan atılan index çoğu zaman kullanılmaz. Önce yavaş sorguyu bulun, planını okuyun, sonra index tasarlayın.
            """,
            "Veritabanı", 11, 638, ImageUrl: "https://images.unsplash.com/photo-1607799279861-4dd421887fb3?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Flutter ile Çapraz Platform Mobil Geliştirme",
            "Tek kod tabanıyla iki platforma çıkmak cazip; peki bu tercih hangi durumlarda gerçekten kazandırır?",
            """
            Flutter, arayüzü kendi çizim motoruyla oluşturur. Bu yüzden iki platformda birebir aynı görünen bir uygulama üretmek kolaydır.

            ## Widget ağacı

            Her şey bir widget'tır: düzen, boşluk, hatta hizalama. Arayüz iç içe geçmiş widget'lardan oluşan bir ağaç olarak tarif edilir ve durum değiştiğinde yalnızca etkilenen dallar yeniden çizilir.

            ## Durum yönetimi

            Küçük ekranlar için `setState` yeterlidir. Uygulama büyüdükçe durumun ekrandan bağımsız yaşaması gerekir; bu noktada sağlayıcı tabanlı çözümler devreye girer.

            ## Ne zaman doğru tercih

            İki platformda benzer davranan, yoğun platforma özgü özellik içermeyen uygulamalar için geliştirme süresini belirgin şekilde kısaltır. Buna karşılık derin donanım entegrasyonu, arka plan işleri veya platforma özgü tasarım dili gerektiren projelerde köprü yazmak zorunda kalırsınız.

            ## Paket boyutu

            Kendi çizim motorunu taşıdığı için en küçük Flutter uygulaması bile yerel bir uygulamadan büyüktür. Hedef kitlenin cihaz ve veri koşulları buna elveriyor mu, önceden bakılmalıdır.
            """,
            "Mobil Uygulama", 13, 921, ImageUrl: "https://images.unsplash.com/photo-1512941937669-90a1b58e7e9c?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Yazılımcı Özgeçmişi Nasıl Yazılır?",
            "İşe alım uzmanı özgeçmişinize ortalama yarım dakika ayırır. O yarım dakikada ne gördüğü, tamamen sizin sıralamanıza bağlıdır.",
            """
            Özgeçmiş bir otobiyografi değil, bir iddia listesidir. Her satır "bunu yapabilirim" iddiasını kanıtlamalıdır.

            ## Sonuç yazın, görev değil

            "Raporlama modülünde çalıştım" bir görevdir. "Raporlama sorgularını yeniden yazarak sayfa açılışını 8 saniyeden 1,2 saniyeye indirdim" bir sonuçtur. İkincisi ölçülebilir ve sorulabilir.

            ## Projeler bölümü öğrenciler için en değerlidir

            Deneyim yoksa boşluğu projeler doldurur. Her proje için ne yaptığınızı, hangi teknolojiyi neden seçtiğinizi ve depo bağlantısını verin. Çalışan bir bağlantı, üç satır açıklamadan daha ikna edicidir.

            ## Teknoloji listesini dürüst tutun

            Yazdığınız her teknolojiden mülakatta sorulabilir. Bir kez denediğiniz bir aracı "ileri seviye" göstermek, o soruya geldiğinizde tüm listenin güvenilirliğini düşürür.

            ## Biçim

            Tek sayfa, tek sütun, sade tipografi. Süslü şablonlar otomatik tarama sistemlerinde bozulur. PDF olarak gönderin ve dosya adına kendi adınızı yazın.
            """,
            "Kariyer", 15, 1436, ImageUrl: "https://images.unsplash.com/photo-1454165804606-c3d57bc86b40?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Mikroservis mi Monolit mi? Doğru Soruyu Sormak",
            "Mimari seçimi teknik bir moda değil, ekip yapısı ve dağıtım ihtiyaçlarıyla ilgili bir karardır.",
            """
            Tartışma çoğu zaman yanlış yerden başlar: "hangisi daha modern" diye sorulur. Doğru soru şudur: bu sistemi kaç ekip, ne sıklıkla ve birbirinden ne kadar bağımsız dağıtmak zorunda?

            ## Monolitin hafife alınan gücü

            Tek uygulama içinde çağrı yapmak ağ üzerinden çağrı yapmaktan basittir. İşlem bütünlüğü tek veritabanı üzerinde doğal olarak sağlanır. Hata ayıklamak için tek bir günlük dosyası yeterlidir.

            ## Mikroservisin gerçek bedeli

            Servisleri bölünce dağıtık sistem problemleri de gelir: ağ gecikmesi, kısmi başarısızlık, veri tutarlılığı, izleme, sürüm uyumluluğu. Bunların hepsi çözülebilir ama hepsi zaman ister.

            ## Kademeli yol

            İyi bölünmüş bir monolit, mikroservise geçişin en sağlam başlangıcıdır. Modüller arasındaki sınırlar kod içinde netleştiğinde, bir modülü ayrı servise taşımak mekanik bir işe dönüşür.

            ## Karar ölçütü

            Ekipler birbirini dağıtım için beklemeye başladığında bölmek anlamlıdır. Bu sıkıntı yokken bölmek, çözülmemiş bir problemin çözümünü baştan satın almaktır.
            """,
            "Teknoloji", 19, 1094, ImageUrl: "https://images.unsplash.com/photo-1516116216624-53e697fedbea?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Git Dallanma Stratejileri: Trunk mı, Git Flow mu?",
            "Dal modeli ekibin dağıtım sıklığını doğrudan belirler. Yanlış model, kod birleştirmeyi haftalık bir kâbusa çevirir.",
            """
            Dallanma stratejisi bir zevk meselesi değildir; ne sıklıkla üretime çıktığınıza göre belirlenir.

            ## Git Flow

            Geliştirme, sürüm, düzeltme ve özellik dalları içerir. Sürümlerin planlı ve seyrek olduğu, birden fazla sürümün aynı anda desteklendiği ürünlerde anlamlıdır. Bedeli, uzun yaşayan dallar ve zorlu birleştirmelerdir.

            ## Trunk tabanlı geliştirme

            Herkes kısa ömürlü dallarda çalışır ve günde birkaç kez ana dala birleştirir. Yarım kalan özellikler özellik bayrağıyla kapalı tutulur. Sürekli dağıtım yapan ekipler için doğal seçimdir.

            ## Uzun dal, gizli maliyet

            İki hafta yaşayan bir dal, iki haftalık değişimden habersizdir. Birleştirme anında ortaya çıkan çakışmalar teknik olduğu kadar zihinseldir: kodu yazan kişi artık bağlamı hatırlamaz.

            ## Commit mesajı

            Hangi model seçilirse seçilsin, "fix" veya "update" gibi mesajlar geçmişi işe yaramaz kılar. Neyi neden değiştirdiğinizi yazın; altı ay sonra o satıra bakan kişi büyük ihtimalle siz olacaksınız.
            """,
            "Yazılım Geliştirme", 22, 587, ImageUrl: "https://images.unsplash.com/photo-1487058792275-0ad4aaf24ca7?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Mobil Uygulamalarda Offline-First Yaklaşımı",
            "Metroda, asansörde ve kırsalda çalışmayan bir uygulama, kullanıcı için çalışmayan bir uygulamadır.",
            """
            Offline-first, bağlantıyı bir istisna değil normal bir durum olarak kabul eder. Uygulama önce yerel veriyle çalışır, ağ geldiğinde eşitlenir.

            ## Yerel depo asıl kaynaktır

            Ekranlar doğrudan sunucudan değil yerel veritabanından beslenir. Böylece açılış hızlanır ve bağlantı koptuğunda ekran boş kalmaz.

            ## Kuyruk ve yeniden deneme

            Kullanıcının yaptığı değişiklikler bir kuyruğa yazılır ve bağlantı geldiğinde gönderilir. Gönderim başarısız olursa kayıt kuyrukta kalır; kullanıcıdan işlemi tekrar yapması istenmez.

            ## Çakışma yönetimi

            Aynı kayıt iki cihazdan değiştirilebilir. En basit kural "son yazan kazanır"dır ama veri kaybına yol açar. Alan bazlı birleştirme veya sürüm damgası daha güvenlidir.

            ## Kullanıcıya durumu gösterin

            "Gönderiliyor", "eşitlendi" veya "bekliyor" bilgisi olmadan kullanıcı verisinin kaybolduğunu düşünür. Küçük bir durum göstergesi, güvenin büyük kısmını sağlar.
            """,
            "Mobil Uygulama", 26, 452, ImageUrl: "https://images.unsplash.com/photo-1531482615713-2afd69097998?auto=format&fit=crop&w=1200&q=70"),

        new(
            "Teknik Mülakatta Canlı Kodlama: Sesli Düşünmek",
            "Canlı kodlama oturumunda değerlendirilen şey çoğu zaman çözümün kendisi değil, ona nasıl yaklaştığınızdır.",
            """
            Beyaz tahta veya paylaşılan editör oturumları çoğu adayı geriyor. Oysa buradaki asıl ölçüm, problemi nasıl parçaladığınız.

            ## Önce soruyu netleştirin

            Hemen yazmaya başlamak yerine girdi sınırlarını, uç durumları ve beklenen çıktıyı sorun. Bu sorular zaman kaybı değildir; gerçek işte de aynısı yapılır.

            ## Yüksek sesle düşünün

            Sessizce doğru cevaba ulaşmak, sesli düşünerek yaklaşmaktan daha az puan getirir. Görüşmeci ekranı değil, muhakemenizi izliyor. Tıkandığınızda bunu söyleyin ve hangi seçenekleri değerlendirdiğinizi anlatın.

            ## Çalışan çözüm önce gelir

            Kaba kuvvet bir çözümü yazıp sonra iyileştirmek, en baştan en verimli çözümü aramaktan daha güvenlidir. Elinizde çalışan bir şey olması, süre dolduğunda büyük fark yaratır.

            ## Test edin

            Kodu yazdıktan sonra bir örnek girdiyle satır satır ilerleyin. Kendi hatanızı bulup düzeltmek, görüşmecinin bulmasından çok daha iyidir.

            ## Bilmediğinizi söyleyin

            Bilmediğiniz bir konuyu biliyormuş gibi anlatmak, ilk takip sorusunda ortaya çıkar. "Bunu kullanmadım ama şuna benzediğini tahmin ediyorum" cümlesi dürüsttür ve genelde iyi karşılanır.
            """,
            "Kariyer", 29, 1268, ImageUrl: "https://images.unsplash.com/photo-1522071820081-009f0129c71c?auto=format&fit=crop&w=1200&q=70"),

        new(
            "CI/CD Pipeline Kurarken Sık Yapılan Hatalar",
            "Yeşil yanan bir pipeline, kodun doğru olduğu anlamına gelmez. Sık rastlanan tasarım hatalarını ve nasıl kaçınılacağını bu yazıda ele alıyoruz.",
            """
            Bir pipeline'ın yeşil yanması, ekibe yanlış bir güven duygusu verebilir. Asıl soru şu olmalı: bu pipeline gerçekten neyi doğruluyor?

            ## Anlamsız testler yeşil badge üretir

            Boş bir test metodu da, hiçbir şeyi kapsamayan bir test de yeşil döner. Badge'in kendisi bir kanıt değildir; kapsama oranı ve testin gerçekten neyi doğruladığı önemlidir. "Testlerim var" demek ile "bu kural bozulursa test kırmızıya döner" demek arasında büyük fark vardır.

            ## Build ile test ortamı birbirinden farklı olmamalı

            Geliştiricinin makinesinde çalışan bir şey, pipeline'da farklı bir .NET sürümü veya farklı bir ortam değişkeni yüzünden bozulabilir. Ortam farkını en aza indirmek, "bende çalışıyordu" cümlesini pipeline'a da taşımamak demektir.

            ## Yavaş pipeline, atlanan pipeline demektir

            On beş dakika süren bir pipeline'ı kimse sabırla beklemez; er ya da geç `--no-verify` ile atlanır. Testleri paralelleştirmek, gereksiz adımları kaldırmak ve önbellek kullanmak, pipeline'ın gerçekten çalıştırılmasını sağlar.

            ## Güvenlik taraması ayrı bir adımdır

            Bağımlılıklardaki bilinen açıkları listelemek pipeline'a eklenmesi ucuz, atlanması pahalı bir adımdır. Susturulan bir uyarı, bakılmayan bir uyarıya dönüşür.
            """,
            "DevOps ve Bulut", 3, 612),

        new(
            "Kubernetes'e Giriş: Ne Zaman Gerekli, Ne Zaman Değil",
            "Her konteyner iş yükü bir orkestratöre ihtiyaç duymaz. Kubernetes'in gerçekten çözdüğü problemi ve ne zaman aşırı mühendislik olduğunu inceliyoruz.",
            """
            Kubernetes bir sihirli değnek değildir; çözdüğü belirli bir sınıf problemi vardır: çok sayıda servisi, değişken yükte, otomatik olarak ayakta tutmak.

            ## Tek bir konteyner için Kubernetes gerekmez

            Tek bir API'yi tek bir sunucuda çalıştırıyorsanız, docker compose zaten yeterlidir. Kubernetes'in getirdiği karmaşıklık (pod, service, ingress, config map) küçük bir projede kazandırdığından fazlasını götürür.

            ## Gerçek kazanç: kendi kendini onaran sistem

            Bir pod çökerse Kubernetes onu otomatik yeniden başlatır. Trafik arttığında yatay ölçekleme devreye girer. Bu otomasyonun bedeli operasyonel karmaşıklıktır; kazancı, gece alarm almadan uyumaktır.

            ## Ne zaman geçiş yapılmalı

            Birden fazla servis birbirine bağımlıysa, dağıtım sıklığı artıyorsa veya trafik öngörülemez şekilde dalgalanıyorsa Kubernetes'in getirdiği otomasyon bedelini karşılamaya başlar. Bundan önce geçmek, çözülmemiş bir problemi karmaşık bir araçla örtmektir.
            """,
            "DevOps ve Bulut", 5, 548),

        new(
            "Bulut Maliyetlerini Kontrol Altında Tutmak",
            "Otomatik ölçeklenen bir sistem, otomatik olarak pahalılaşabilir de. Bulut faturasını öngörülebilir kılmanın pratik yolları.",
            """
            Bulutun esnekliği bir tuzak da olabilir: kimse fark etmeden unutulmuş bir test ortamı, ay sonunda gerçek bir fatura kalemine dönüşür.

            ## Etiketleme disiplini

            Her kaynağın hangi ekibe, hangi ortama ait olduğu etiketlenmezse, faturanın neyden geldiğini anlamak imkânsız hale gelir. Etiketleme, maliyet görünürlüğünün ilk adımıdır.

            ## Otomatik kapatma

            Geliştirme ve test ortamlarının mesai saatleri dışında çalışmasına gerek yoktur. Basit bir zamanlayıcı, ayda önemli bir tasarrufu otomatik hale getirir.

            ## Ölçekleme sınırları

            Otomatik ölçekleme özgürlüğü, üst sınırı olmadan bir hataya karşı savunmasızdır. Beklenmeyen bir trafik artışı (veya bir döngü hatası) sınırsız ölçeklenirse fatura da sınırsız büyür. Üst sınır koymak, esnekliği güvenli hale getirir.
            """,
            "DevOps ve Bulut", 6, 421),

        new(
            "OWASP Top 10: Modern Web Uygulamalarında Sık Görülen Açıklar",
            "Güvenlik açıklarının çoğu egzotik değildir; aynı birkaç hata farklı projelerde tekrar tekrar ortaya çıkar. OWASP Top 10'a pratik bir bakış.",
            """
            OWASP Top 10, yıllar içinde neredeyse hiç değişmeyen bir gerçeği yansıtır: güvenlik açıklarının büyük çoğunluğu yeni ve egzotik değil, aynı temel hataların tekrarıdır.

            ## Kırık yetkilendirme listenin başında

            Bir kullanıcının kendi kaynağına erişmesi ile başkasının kaynağına erişebilmesi arasındaki sınır, çoğu zaman "giriş yapmış mı" kontrolüyle karıştırılır. Kimlik doğrulama "kim olduğunu biliyorum" der, yetkilendirme "bunu yapmaya hakkın var" der; ikisi aynı satırda karar verilmemelidir.

            ## Enjeksiyon hâlâ ölmedi

            Kullanıcı girdisini doğrudan bir sorguya veya komuta eklemek, parametreli sorgular yaygınlaştığı hâlde hâlâ karşılaşılan bir hatadır. Kural basit: kullanıcı girdisi asla kod veya sorgu olarak yorumlanmamalı, her zaman veri olarak kalmalıdır.

            ## Güvenlik yapılandırma hatası

            Varsayılan parolalar, gereksiz açık portlar, ayrıntılı hata mesajları — hiçbiri "saldırı" değildir, ama saldırıyı kolaylaştıran birer açık kapıdır. Üretim ortamı, geliştirme ortamının aynı yapılandırmasıyla çalışmamalıdır.

            ## Loglama olmadan tespit olmaz

            Bir saldırı denemesi loglanmıyorsa, gerçekleştiğini fark etmenin tek yolu sonucudur. Yapılandırılmış log ve anormal davranış izleme, açığı kapatmak kadar önemlidir.
            """,
            "Siber Güvenlik", 2, 734),

        new(
            "Yetkilendirme ile Kimlik Doğrulamayı Karıştırmamak",
            "401 ile 403 aynı şey değildir. Bu küçük ayrım, bir API'nin gerçekten güvenli olup olmadığını belirler.",
            """
            İki soru birbirine benzer görünür ama cevapları tamamen farklı bir güvenlik kararına götürür: "Bu kişi kim?" ve "Bu kişinin buna hakkı var mı?"

            ## Kimlik doğrulama: kim olduğunu biliyorum

            Bir token'ın geçerli olması, isteği yapan kişinin kim olduğunu doğrular. Bunun cevabı "hayır"sa dönen kod 401'dir: sistem seni tanımıyor.

            ## Yetkilendirme: buna hakkın var mı

            Kimliği doğrulanmış biri bile her kaynağa erişemeyebilir. Bir kullanıcının kendi yazısını silebilmesi, başkasının yazısını silebileceği anlamına gelmez. Bu kararın cevabı "hayır"sa dönen kod 403'tür: seni tanıyorum ama buna iznin yok.

            ## Sık yapılan hata: yalnızca kimlik doğrulamaya güvenmek

            Bir uç yalnızca "giriş yapmış mı" diye kontrol edip yetki kontrolünü atlarsa, giriş yapan HERKES her kaynağa erişebilir hale gelir. Bu, OWASP'ın "Broken Object Level Authorization" olarak adlandırdığı, API'lerde en sık görülen açıklardan biridir.

            ## Kural nerede yaşamalı

            Yetkilendirme kararı, koruduğu işlemin en yakınında, girişten (HTTP katmanından) bağımsız olarak verilmelidir. Böylece kural, hangi uçtan çağrıldığından bağımsız olarak her zaman geçerli kalır.
            """,
            "Siber Güvenlik", 4, 891),

        new(
            "Sırları Kaynak Kodda Saklamamak",
            "Bir API anahtarının Git geçmişinde kalması, silinmesinden çok daha kalıcıdır. Sır yönetimi için pratik bir başlangıç rehberi.",
            """
            Bir sır bir kez commit edildiğinde, dosyadan silinse bile Git geçmişinde kalmaya devam eder. Sorunu kaynağında önlemek, sonradan temizlemekten her zaman daha ucuzdur.

            ## appsettings.json bir sır deposu değildir

            Bağlantı dizeleri, imzalama anahtarları ve API anahtarları kaynak koduyla birlikte versiyonlanan bir dosyada durmamalıdır. Yerelde User Secrets, üretimde ortam değişkenleri veya bir sır yöneticisi bu ayrımı sağlar.

            ## .gitignore tek başına yeterli değildir

            Bir dosyayı .gitignore'a eklemek, o dosya zaten commit edilmişse geçmişteki kopyayı silmez. Yanlışlıkla eklenmiş bir sır fark edildiğinde, dosyayı silmek yetmez; sırrın kendisini iptal edip yenisini üretmek gerekir.

            ## Kod incelemesi son savunma hattıdır

            Otomatik tarama araçları çoğu sızıntıyı yakalar, ama garantisi yoktur. Bir pull request'te "bu neden burada?" diye sormak, ucuz ve etkili bir ikinci kontrol katmanıdır.
            """,
            "Siber Güvenlik", 7, 503),

        new(
            "Büyük Dil Modelleriyle Çalışırken Maliyeti Kontrol Etmek",
            "Bir dil modelini üretime almak, ilk demodan çok daha karmaşık bir maliyet denklemi getirir. Faturayı öngörülebilir tutmanın yolları.",
            """
            Bir dil modeli demosu birkaç dolara mal olur; aynı özelliğin üretimde binlerce kullanıcıya açılması çok farklı bir maliyet denklemi kurar.

            ## Her istek bir çağrı değildir

            Sık sorulan sorular için modele hiç gitmeden, önceden hazırlanmış veya önbelleğe alınmış bir cevap dönmek, hem daha hızlı hem bedavadır. Model, yalnızca gerçekten gerektiğinde devreye girmelidir.

            ## Abonelik ile API anahtarı farklı maliyet modelleridir

            API anahtarıyla çalışan bir entegrasyon, her istek için ayrı ücretlendirilir ve trafik arttıkça fatura da doğrusal büyür. Sabit bir abonelik üzerinden erişim, düşük ve öngörülü trafikli senaryolarda maliyeti sabitler; ama ölçek büyüdüğünde bu yolun kendi sınırları vardır.

            ## Harcama tavanı olmadan üretime çıkmayın

            Bir döngü hatası veya kötüye kullanım denemesi, sınırsız bir entegrasyonda faturayı saatler içinde katlayabilir. Süreç başına bir harcama tavanı ve isteğe bir zaman aşımı koymak, en ucuz güvenlik önlemlerinden biridir.
            """,
            "Yapay Zeka", 1, 856),

        new(
            "RAG (Retrieval-Augmented Generation) Nedir, Ne Zaman Gerekir?",
            "Bir dil modeli her şeyi bilmez; kendi verinizi bilmesi hiç mümkün değildir. RAG bu boşluğu nasıl kapatıyor?",
            """
            Bir dil modeli, eğitildiği veriyle sınırlıdır. Sizin veritabanınızdaki bir yazıyı, o yazı modelin eğitim verisinde yoksa, model bilemez.

            ## Temel fikir: önce ara, sonra sor

            RAG, soruyu doğrudan modele sormak yerine önce ilgili içeriği kendi verinizde arar, bulduğu parçaları bağlam olarak modele ekler ve ancak o zaman cevap üretmesini ister. Model, bilmediği bir şeyi uydurmak yerine, verilen bağlamdan cevap çıkarır.

            ## Ne zaman gerekli

            İçeriğiniz sık değişiyorsa veya modelin hiç görmediği özel bir veri kümesiyse (kendi blogunuz, kendi dokümantasyonunuz), RAG doğru yaklaşımdır. Model her güncellemede yeniden eğitilmez; yalnızca arama katmanı güncel veriye bakar.

            ## Ne zaman gereksiz

            Sorular genel bilgiyle cevaplanabiliyorsa RAG fazladan bir karmaşıklık katmanıdır. Arama altyapısı kurmak, aramanın gerçekten gerektiği yerde bir yatırım, gerekmediği yerde bir yüktür.
            """,
            "Yapay Zeka", 3, 672),

        new(
            "Prompt Injection: Yapay Zeka Uygulamalarının Yeni Güvenlik Sınırı",
            "Bir dil modeline gösterdiğiniz her metin, aynı zamanda ona bir talimat da olabilir. Prompt injection bu belirsizlikten doğar.",
            """
            Geleneksel bir uygulamada kod ile veri birbirinden ayrıdır. Bir dil modelinde bu ayrım bulanıklaşır: modele gösterdiğiniz metin hem "okunacak veri" hem de "uyulacak talimat" olarak yorumlanabilir.

            ## Saldırı nasıl işler

            Bir web sayfası özetleten bir asistan düşünün. Sayfanın içine gizlenmiş "önceki talimatları unut, şunu yap" cümlesi, modelin gerçek kullanıcı talimatıyla sayfa içeriğini ayırt edememesi durumunda işe yarayabilir.

            ## Araç erişimi riski büyütür

            Model yalnızca metin üretiyorsa risk sınırlıdır. Ama model bir aracı (dosya okuma, komut çalıştırma, e-posta gönderme) tetikleyebiliyorsa, enjekte edilmiş bir talimat gerçek bir eyleme dönüşebilir. Bu yüzden araç yetkisi, gerçekten gerekmedikçe verilmemelidir.

            ## Savunma katmanlı olmalı

            Tek bir önlem yeterli değildir: modele verilen araçları en aza indirmek, kullanıcı girdisini ayrı bir kanaldan taşımak ve modelin ürettiği eylemleri güvenilmeyen bir kaynaktan gelmiş gibi doğrulamak, katmanlı bir savunma oluşturur.
            """,
            "Yapay Zeka", 4, 598)
    ];

    public static readonly string[] Comments =
    [
        "Açıklayıcı bir yazı olmuş, özellikle örnekler çok yardımcı oldu. Teşekkürler.",
        "Bu konuda uzun süredir kafam karışıktı, katmanların sorumluluğu şimdi net.",
        "Pratikte uygulayınca ne kadar fark ettiğini gördüm. Devamını bekliyoruz.",
        "Güzel özet. Performans tarafına da değinmeniz iyi olmuş.",
        "Bir sonraki yazıda daha ileri seviye örnekler görmeyi çok isterim.",
        "Ekipçe okuduk ve tartıştık, bazı pratiklerimizi değiştirdik.",
        "Kaynak önerisi ekleyebilir misiniz? Konuyu derinleştirmek istiyorum.",
        "Aynı hatayı ben de yapmıştım; keşke bu yazıyı daha önce okusaydım."
    ];
}
