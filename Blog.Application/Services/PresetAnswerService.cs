using Blog.Application.Abstractions.Services;
using Blog.Application.Chat;
using Blog.Application.DTOs;

namespace Blog.Application.Services;

/// <summary>
/// Hazir sorulari veritabanindan cevaplar (Katman 0 ve 1).
/// </summary>
/// <remarks>
/// Bu katmanin varlik sebebi hiz ve kesinlik: cevaplar birkac milisaniyede
/// doner, dil modeli kotasindan hicbir sey yemez ve uydurma bilgi icermesi
/// teknik olarak mumkun degildir. Model yalnizca bu katalogun disinda kalan
/// sorular icin devreye girer.
/// </remarks>
public sealed class PresetAnswerService
{
    private const int ListSize = 5;
    private const int SuggestionCount = 3;

    private readonly IPostService _postService;
    private readonly ICategoryService _categoryService;
    private readonly SiteInfo _siteInfo;

    public PresetAnswerService(
        IPostService postService,
        ICategoryService categoryService,
        SiteInfo siteInfo)
    {
        _postService = postService;
        _categoryService = categoryService;
        _siteInfo = siteInfo;
    }

    public async Task<ChatResponseDTO> AnswerAsync(
        ChatPreset preset,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);

        return preset.Kind switch
        {
            ChatPresetKind.PopularPosts => PostList(preset,
                await SourcesAsync(_postService.GetPopularPostsAsync(ListSize, cancellationToken)),
                "En çok okunan yazılar şunlar:",
                "Henüz görüntülenme almış bir yazı yok."),

            ChatPresetKind.LatestPosts => PostList(preset,
                await SourcesAsync(_postService.GetLatestPostsAsync(ListSize, cancellationToken)),
                "Son eklenen yazılar:",
                "Sitede henüz yayınlanmış bir yazı yok."),

            ChatPresetKind.Categories => await CategoriesAsync(preset, cancellationToken),

            ChatPresetKind.FeaturedPost => await FeaturedAsync(preset, cancellationToken),

            ChatPresetKind.About => Respond(preset, [], _siteInfo.About),

            ChatPresetKind.HowToWrite => Respond(preset, [], _siteInfo.HowToWrite),

            _ => Respond(preset, [], "Bu soruya şu an cevap veremiyorum.")
        };
    }

    /// <summary>Cevabin altinda gosterilecek, az once sorulanin disindaki oneriler.</summary>
    public IReadOnlyList<ChatPresetDTO> SuggestionsExcept(string? usedPresetId) =>
        ChatPresets.All
            .Where(preset => !string.Equals(preset.Id, usedPresetId, StringComparison.OrdinalIgnoreCase))
            .Take(SuggestionCount)
            .Select(ToDto)
            .ToList();

    public static ChatPresetDTO ToDto(ChatPreset preset) => new()
    {
        Id = preset.Id,
        Question = preset.Question,
        Icon = preset.Icon
    };

    public static ChatSourceDTO ToSource(PostDTO post) => new()
    {
        Kind = ChatSourceKind.Post,
        Title = post.Title,
        Slug = post.Slug,
        Summary = post.Summary,
        CategoryName = post.CategoryName
    };

    private static async Task<IReadOnlyList<ChatSourceDTO>> SourcesAsync(Task<IReadOnlyList<PostDTO>> query) =>
        (await query).Select(ToSource).ToList();

    /// <summary>
    /// Liste bos donduyunde bos bir kart listesi degil, durumu anlatan bir
    /// cumle gosterilir; kullanici "bot bozuk mu" diye dusunmesin.
    /// </summary>
    private ChatResponseDTO PostList(
        ChatPreset preset,
        IReadOnlyList<ChatSourceDTO> sources,
        string whenAny,
        string whenEmpty) =>
        Respond(preset, sources, sources.Count > 0 ? whenAny : whenEmpty);

    private async Task<ChatResponseDTO> CategoriesAsync(ChatPreset preset, CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllOrderedByNameAsync(cancellationToken);

        var sources = categories.Select(category => new ChatSourceDTO
        {
            Kind = ChatSourceKind.Category,
            Title = category.Name,
            Slug = category.Slug,
            Summary = category.PostCount == 1 ? "1 yazı" : $"{category.PostCount} yazı"
        }).ToList();

        var answer = categories.Count switch
        {
            0 => "Henüz tanımlanmış bir kategori yok.",
            1 => "Sitede tek bir kategori var:",
            _ => $"Sitede {categories.Count} kategori var:"
        };

        return Respond(preset, sources, answer);
    }

    private async Task<ChatResponseDTO> FeaturedAsync(ChatPreset preset, CancellationToken cancellationToken)
    {
        var post = await _postService.GetFeaturedPostAsync(cancellationToken);

        return post is null
            ? Respond(preset, [], "Şu an öne çıkarılmış bir yazı yok.")
            : Respond(preset, [ToSource(post)], $"Öne çıkan yazı: {post.Title}");
    }

    private ChatResponseDTO Respond(
        ChatPreset preset,
        IReadOnlyList<ChatSourceDTO> sources,
        string answer) => new()
        {
            Answer = answer,
            Sources = sources,
            Origin = ChatAnswerOrigin.Preset,
            Suggestions = SuggestionsExcept(preset.Id)
        };
}
