using Blog.Domain.Common;

namespace Blog.Application.Chat;

/// <summary>Hazir sorunun hangi veriyi getirecegi.</summary>
public enum ChatPresetKind
{
    PopularPosts,
    LatestPosts,
    Categories,
    FeaturedPost,
    About,
    HowToWrite
}

/// <summary>
/// Tek bir hazir soru. <paramref name="Keywords"/> serbest metin eslemesi
/// icindir ve slug bicimindedir ("en-populer"), cunku esleme
/// <see cref="SlugGenerator"/> ile normallestirilmis metin uzerinde yapilir.
/// </summary>
public sealed record ChatPreset(
    string Id,
    ChatPresetKind Kind,
    string Question,
    string Icon,
    IReadOnlyList<string> Keywords);

/// <summary>
/// Hazir soru katalogu ve serbest metin eslemesi.
/// </summary>
/// <remarks>
/// Katalogun sunucuda durmasinin sebebi: yeni bir hazir soru eklemek icin
/// JavaScript'e dokunmak gerekmesin. Arayuz cipleri /api/chat/presets
/// ucundan okur.
/// </remarks>
public static class ChatPresets
{
    /// <summary>
    /// Serbest metin eslemesinin uygulanacagi en uzun mesaj. Uzun ve ayrintili
    /// bir soru icinde "populer" gecmesi, o sorunun hazir cevapla
    /// karsilanabilecegi anlamina gelmez; boyle sorular modele gider.
    /// Yanlis esleme, gec cevaptan kotudur.
    /// </summary>
    private const int MaxMatchableLength = 80;

    public static IReadOnlyList<ChatPreset> All { get; } =
    [
        new("popular", ChatPresetKind.PopularPosts, "En popüler yazılar neler?", "flame",
            ["en-populer", "populer-yazi", "en-cok-okunan", "cok-okunan", "en-begenilen", "trend"]),

        new("latest", ChatPresetKind.LatestPosts, "Son eklenen yazılar", "calendar",
            ["son-eklenen", "en-yeni", "yeni-yazi", "son-yazi", "guncel-yazi", "son-paylasim"]),

        new("categories", ChatPresetKind.Categories, "Hangi kategoriler var?", "grid",
            ["kategori", "hangi-konular", "konu-basliklari", "hangi-alanlar"]),

        new("featured", ChatPresetKind.FeaturedPost, "Öne çıkan yazı", "bookmark",
            ["one-cikan", "manset", "vitrin"]),

        new("about", ChatPresetKind.About, "Bu proje nasıl yapıldı?", "code",
            ["bu-proje", "hangi-teknoloji", "nasil-yapildi", "teknoloji-yigini",
             "hangi-dil", "kim-yapti", "hangi-mimari", "site-hakkinda"]),

        new("howto", ChatPresetKind.HowToWrite, "Nasıl yazı yazarım?", "pen",
            ["nasil-yazi-yaz", "yazi-nasil-ekle", "nasil-uye", "uye-ol", "kayit-ol",
             "nasil-katilir", "yazar-ol"])
    ];

    public static ChatPreset? ById(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(preset => string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Serbest metni bir hazir soruya baglar. Eslesme yoksa null doner ve
    /// soru bir ust katmana (dil modeline) devredilir.
    /// </summary>
    public static ChatPreset? Match(string? message)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > MaxMatchableLength)
            return null;

        // SlugGenerator zaten Turkce karakterleri sadelestirip her seyi
        // tireli kucuk harfe indiriyor; ayni isi ikinci kez yazmak yerine
        // eslesme anahtarlari da slug biciminde tutuldu.
        var normalized = SlugGenerator.Generate(message);

        return All.FirstOrDefault(preset =>
            preset.Keywords.Any(keyword => normalized.Contains(keyword, StringComparison.Ordinal)));
    }
}
