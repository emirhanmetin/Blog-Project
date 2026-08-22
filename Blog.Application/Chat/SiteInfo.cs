namespace Blog.Application.Chat;

/// <summary>
/// Sohbet botunun site hakkinda soylediklerinin tek kaynagi. Metinler koda
/// gomulu degil yapilandirmadan gelir ("SiteInfo" bolumu); boylece proje
/// anlatimi degistiginde yeniden derleme gerekmez.
/// </summary>
/// <remarks>
/// Bu tip yapilandirma <see cref="Default"/> ile gelen degerlerin uzerine
/// yazilarak kullanilir; bolum hic tanimli degilse varsayilanlar gecerlidir.
/// Yapay zeka katmani da sistem promptunu bu metinlerden kurar, dolayisiyla
/// hazir cevaplarla model cevaplari ayni bilgiyi anlatir.
/// </remarks>
public sealed class SiteInfo
{
    public const string SectionName = "SiteInfo";

    public string Name { get; set; } = "Blog";

    /// <summary>Botun kendini tanitirken kullandigi tek cumlelik ozet.</summary>
    public string Description { get; set; } =
        "Yazılım geliştirme, teknoloji, veritabanı ve mobil uygulama üzerine yazılar yayınlayan bir blog.";

    /// <summary>"Bu proje nasıl yapıldı?" hazir sorusunun cevabi.</summary>
    public string About { get; set; } =
        """
        Bu blog, .NET 10 üzerinde Clean Architecture ile geliştirilmiş bir projedir.

        • Katmanlar: Domain (varlıklar ve iş kuralları), Application (servis arayüzleri
          ve DTO'lar), Infrastructure (EF Core, Identity, repository'ler), WebUI (REST
          controller'ları ve arayüz).
        • Veritabanı: SQL Server, Entity Framework Core ve soft delete ile.
        • Kimlik doğrulama: JWT tabanlı, rol bazlı yetkilendirme.
        • Arayüz: derleme adımı olmayan, hash tabanlı yönlendirme kullanan tek sayfalık
          bir istemci; REST API'yi tüketir.
        • Dağıtım: tek "docker compose up" komutuyla ayağa kalkar.
        """;

    /// <summary>"Nasıl yazı yazarım?" hazir sorusunun cevabi.</summary>
    public string HowToWrite { get; set; } =
        """
        Yazı yayınlamak için önce bir hesap açman gerekiyor:

        1. Sağ üstteki menüden "Kayıt Ol" ile ücretsiz hesap oluştur.
        2. Giriş yaptıktan sonra kullanıcı menüsünde "Yeni Yazı" görünür.
        3. Başlık, özet, içerik ve kategori girip yayınla — adres (slug) başlıktan
           otomatik üretilir.

        Yazdığın yazıları "Yazılarım" sayfasından düzenleyebilir veya silebilirsin.
        """;

    public static SiteInfo Default => new();
}
