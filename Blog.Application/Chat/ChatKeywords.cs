using Blog.Domain.Common;

namespace Blog.Application.Chat;

/// <summary>
/// Serbest bir sorudan arama terimleri cikarir.
/// </summary>
/// <remarks>
/// Yazi deposundaki arama tek bir metni "LIKE %terim%" ile Baslik ve Ozet
/// alanlarinda arar. Sorunun tamamini oldugu gibi gondermek hicbir sey
/// bulmaz ("Docker ile ilgili yaziniz var mi?" diye bir baslik yoktur);
/// bu yuzden soru anlamli kelimelerine ayrilir ve her biri ayri aranir.
/// </remarks>
public static class ChatKeywords
{
    /// <summary>Aranacak en fazla terim sayisi; her terim bir veritabani sorgusu demektir.</summary>
    public const int MaxTerms = 4;

    /// <summary>
    /// Uc harfe kadar inilir cunku bir yazilim blogunda en ayirt edici
    /// terimler kisaltmalardir: JWT, SQL, API, EF, ORM. Daha kisa Turkce
    /// dolgu kelimeleri (ne, mi, bu) zaten iki harflidir ve elenir.
    /// </summary>
    private const int MinTokenLength = 3;

    /// <summary>
    /// Bu uzunluga kadar olan token'lar kisaltma sayilir ve siralamada one
    /// alinir. Aksi halde uzunluga gore siralama onlari en sona atar ve
    /// terim kotasi dolunca elenirler: "JWT ile kimlik dogrulama nasil
    /// yapilir" sorusunda "dogrulama", "yapilir" ve "kimlik" secilip
    /// sorunun asil konusu olan "jwt" disarida kalirdi.
    /// </summary>
    private const int AcronymLength = 4;

    /// <summary>
    /// Uzun kelimeler govdesine indirgenir. Turkcede ekler sonda oldugu icin
    /// bas taraf sabittir: "veritabanlari" -> "veritab" ile "Veritabani"
    /// basligini yakalar. Tam kelimeyle arama bunu kaciririr.
    /// </summary>
    private const int StemLength = 6;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "acaba", "ama", "ancak", "bana", "bazi", "belki", "beni", "benim", "beri",
        "bile", "bir", "biri", "birkac", "bize", "bunu", "bunun", "burada", "cok",
        "cunku", "daha", "diye", "eger", "gibi", "hangi", "hakkinda", "hani", "hem",
        "hep", "hepsi", "her", "hic", "icin", "ile", "ilgili", "ise", "kadar", "kendi",
        "kim", "mi", "mu", "musun", "nasil", "ne", "neden", "nedir", "nerede", "niye",
        "olan", "olarak", "onlar", "onun", "sana", "sen", "senin", "siz", "sonra",
        "sunu", "tum", "vardir", "veya", "yani", "yine", "yoksa",
        // Sitenin kendisini anlatan kelimeler her yaziyi esler, ayirt edici degil.
        "blog", "site", "sitede", "sayfa", "yazi", "yazilar", "yazin", "yaziniz",
        "makale", "icerik", "konu", "bulabilirim", "onerir", "onerebilir",

        // Soru kaliplarinin dolgu kelimeleri. Ozet alanlarinda sikca gectikleri
        // icin elenmezlerse alakasiz yazilari baglama sokuyorlar: "veritabani
        // performansi hakkinda BILGI ver" sorusu, ozetinde "bilgi" gecen her
        // yaziyi getiriyordu.
        "bilgi", "bilgisi", "detay", "detayli", "anlat", "anlatir", "bahset",
        "goster", "ogrenmek", "istiyorum", "var", "yok", "kac", "peki"
    };

    /// <summary>
    /// Sorudan en ayirt edici terimleri dondurur. Hicbir sey kalmazsa bos
    /// liste doner ve cagiran taraf baglami baska bir yoldan kurar.
    /// </summary>
    public static IReadOnlyList<string> Extract(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return [];

        // SlugGenerator Turkce karakterleri sadelestirip her seyi tireli
        // kucuk harfe cevirir; ayni normallestirmeyi ikinci kez yazmak yerine
        // ciktisi token'lara bolunur.
        var tokens = SlugGenerator.Generate(message).Split('-', StringSplitOptions.RemoveEmptyEntries);

        return tokens
            .Where(token => token.Length >= MinTokenLength && !StopWords.Contains(token))
            .Distinct(StringComparer.Ordinal)
            // Once kisaltmalar, sonra uzun kelimeler: ikisi de kisa Turkce
            // dolgu kelimelerinden daha ayirt edicidir.
            .OrderByDescending(token => token.Length <= AcronymLength)
            .ThenByDescending(token => token.Length)
            .Take(MaxTerms)
            .Select(Stem)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static string Stem(string token) =>
        token.Length > StemLength ? token[..StemLength] : token;
}
