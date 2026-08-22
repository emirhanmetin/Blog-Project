namespace Blog.Infrastructure.AI;

/// <summary>
/// "claude" komut satiri aracinin calistirilma ayarlari ("Claude" bolumu).
/// </summary>
public sealed class ClaudeCliOptions
{
    public const string SectionName = "Claude";

    /// <summary>
    /// Kapatilirsa sohbet botu modelsiz calisir: hazir sorular ve arama
    /// yedegi devrede kalir. Sunum makinesinde kotayi korumak icin
    /// gecici olarak kapatmak isteyebilirsin.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Calistirilacak dosya. Bos birakilirsa isletim sistemine gore
    /// cozulur; Windows'ta "claude.cmd" gerekir, uzantisiz "claude"
    /// dosyasi bir kabuk betigidir ve dogrudan baslatilamaz.
    /// </summary>
    public string? ExecutablePath { get; set; }

    public string Model { get; set; } = "sonnet";

    /// <summary>Birincil model limite takilirsa denenecek model.</summary>
    public string FallbackModel { get; set; } = "haiku";

    /// <summary>Bu sureyi asan surec oldurulur ve soru yedek katmana duser.</summary>
    public int TimeoutSeconds { get; set; } = 45;

    /// <summary>
    /// Surec basina harcama tavani. Abonelikle calisirken fatura degil
    /// kacak surec frenidir: donguye giren bir cagri burada durur.
    /// </summary>
    public decimal MaxBudgetUsd { get; set; } = 0.10m;

    /// <summary>
    /// Ayni anda calisacak en fazla surec. Her surec yuzlerce MB bellek
    /// ve bir Node calisma zamani demektir; sinirsiz birakmak sunucuyu
    /// tek bir istek dalgasiyla dusurur.
    /// </summary>
    public int MaxConcurrency { get; set; } = 2;

    /// <summary>
    /// "claude setup-token" ile uretilen uzun omurlu abonelik token'i.
    /// Bos birakilirsa makinedeki mevcut oturum kullanilir (yerelde
    /// boyle calisir); Docker icinde tanimlanmasi gerekir.
    /// </summary>
    public string? OAuthToken { get; set; }
}
