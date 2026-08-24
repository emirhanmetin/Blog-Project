using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Blog.Application.DTOs;

/// <summary>
/// Sohbet istegi. Gecmis istemcide (sessionStorage) tutulur ve her istekte
/// yeniden gonderilir; sunucu durumsuzdur ve sohbet icin veritabani tablosu
/// yoktur. Istemciden gelen hicbir sinir guvenilir sayilmaz, hepsi burada
/// dogrulanir.
/// </summary>
public class ChatRequestDTO
{
    /// <summary>Sunucunun dikkate alacagi en fazla gecmis tur sayisi.</summary>
    public const int MaxHistoryTurns = 8;

    [Required(ErrorMessage = "Mesaj zorunludur.")]
    [StringLength(1000, MinimumLength = 1, ErrorMessage = "Mesaj 1-1000 karakter olmalıdır.")]
    public string Message { get; set; } = null!;

    /// <summary>
    /// Hazir soru cipine basildiysa dolu gelir. Doluysa metin eslemeye hic
    /// bakilmaz; cevap dogrudan ilgili hazir sorudan uretilir.
    /// </summary>
    [StringLength(40)]
    public string? PresetId { get; set; }

    /// <summary>
    /// Kullanicinin o an okudugu yazinin slug'i. Yapay zeka katmaninda
    /// baglama eklenir; hazir sorularda kullanilmaz.
    /// </summary>
    [StringLength(200)]
    public string? CurrentSlug { get; set; }

    /// <summary>Onceki turlar. Sunucu yalnizca son <see cref="MaxHistoryTurns"/> turu alir.</summary>
    public IReadOnlyList<ChatTurnDTO>? History { get; set; }
}

/// <summary>Sohbet gecmisindeki tek bir tur.</summary>
public class ChatTurnDTO
{
    [Required]
    [RegularExpression("^(user|assistant)$", ErrorMessage = "Rol yalnızca 'user' veya 'assistant' olabilir.")]
    public string Role { get; set; } = null!;

    [Required]
    [StringLength(4000)]
    public string Content { get; set; } = null!;
}

/// <summary>
/// Sohbet cevabi. Cevabi hangi katmanin urettigi <see cref="Origin"/> ile
/// bildirilir ama sozlesme her katmanda aynidir: arayuz farki bilmez.
/// </summary>
public class ChatResponseDTO
{
    public string Answer { get; set; } = null!;

    /// <summary>Cevabin dayandigi yazi veya kategoriler. Arayuz bunlari link olarak gosterir.</summary>
    public IReadOnlyList<ChatSourceDTO> Sources { get; set; } = [];

    public ChatAnswerOrigin Origin { get; set; }

    /// <summary>Cevabin altinda gosterilecek devam onerileri.</summary>
    public IReadOnlyList<ChatPresetDTO> Suggestions { get; set; } = [];

    /// <summary>
    /// Bu cevabin tukettigi token. Yalnizca dil modeli calistiginda dolar;
    /// hazir soru ve arama yedegi model cagirmadigi icin null kalir — bu,
    /// uc katmanli tasarimin maliyet farkini arayuzde gorunur kilar.
    /// </summary>
    public ChatUsageDTO? Usage { get; set; }
}

/// <summary>
/// Tek bir model cagrisinin token tuketimi.
/// </summary>
/// <remarks>
/// Abonelikle calisildigi icin <see cref="CostUsd"/> bir fatura degil, kota
/// tuketiminin olculebilir karsiligidir; arayuzde de boyle etiketlenir.
/// </remarks>
public class ChatUsageDTO
{
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }

    /// <summary>Onbellekten okunan giris — en ucuz token turu.</summary>
    public int CacheReadTokens { get; set; }

    /// <summary>Onbellege yazilan giris; ilk cagride yuksek, sonrakilerde dusuktur.</summary>
    public int CacheCreationTokens { get; set; }

    public int TotalTokens { get; set; }
    public decimal CostUsd { get; set; }
}

/// <summary>Cevabi ureten katman.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ChatAnswerOrigin
{
    /// <summary>Hazir soru: veritabanindan kesin cevap, yapay zeka kullanilmadi.</summary>
    Preset,

    /// <summary>Serbest soru: dil modeli cevapladi.</summary>
    Ai,

    /// <summary>Model kullanilamadi; arama sonucuyla yetinildi.</summary>
    Fallback
}

/// <summary>Cevaba kaynaklik eden baglanti.</summary>
public class ChatSourceDTO
{
    public ChatSourceKind Kind { get; set; }
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Summary { get; set; }
    public string? CategoryName { get; set; }
}

/// <summary>Kaynagin turu. Arayuz istemci tarafi yolunu buna gore kurar.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ChatSourceKind
{
    Post,
    Category
}

/// <summary>Arayuzde cip olarak gosterilen hazir soru.</summary>
public class ChatPresetDTO
{
    public string Id { get; set; } = null!;
    public string Question { get; set; } = null!;

    /// <summary>Arayuzdeki ikon anahtari (app.js icindeki icon sozlugu ile ayni isimler).</summary>
    public string Icon { get; set; } = null!;
}
