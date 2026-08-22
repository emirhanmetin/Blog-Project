using Blog.Application.Abstractions.Persistence;
using Blog.Application.Abstractions.Services;
using Blog.Application.DTOs;

namespace Blog.Application.Services;

/// <summary>
/// Yonetici panelinin ozet verisini toplar.
/// </summary>
/// <remarks>
/// Bu servis YETKI KONTROLU YAPMAZ ve bu bilincli bir tercihtir. Diger
/// servislerdeki sahiplik kurallari (bkz. ADR-0003) kayit BAZINDA karar
/// verir — "bu yaziya sen dokunabilir misin" sorusunun cevabi isteyen kisiye
/// gore degisir, dolayisiyla kural veriyle birlikte durmalidir.
///
/// Burada ise karar kayit bazinda degil: panele ya girilir ya girilmez. Bu,
/// rol bazli bir kapidir ve ASP.NET Core'un <c>[Authorize(Roles = ...)]</c>
/// niteligi tam olarak bunun icindir. Ayni kontrolu bir de servis icinde
/// tekrarlamak, ayni kurali iki yerden yonetmek olurdu.
/// </remarks>
public class DashboardService : IDashboardService
{
    private const int ListSize = 5;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPostService _postService;
    private readonly ICommentService _commentService;
    private readonly ICategoryService _categoryService;

    public DashboardService(
        IUnitOfWork unitOfWork,
        IPostService postService,
        ICommentService commentService,
        ICategoryService categoryService)
    {
        _unitOfWork = unitOfWork;
        _postService = postService;
        _commentService = commentService;
        _categoryService = categoryService;
    }

    public async Task<DashboardDTO> GetAsync(CancellationToken cancellationToken = default)
    {
        // Kategoriler yazi sayilarini zaten tasiyor (tek sorguda gelir);
        // ayrica bir sayim yapilmiyor.
        var categories = await _categoryService.GetAllOrderedByNameAsync(cancellationToken);

        // Yalnizca toplam sayi icin en kucuk sayfa isteniyor: PagedResult
        // TotalCount'u zaten dondurur, bu yuzden ayri bir sayim ucu
        // eklemeye gerek yok.
        var firstPage = await _postService.GetPagedAsync(
            new PageRequest { Page = 1, PageSize = 1 },
            cancellationToken: cancellationToken);

        var mostRead = await _postService.GetPopularPostsAsync(ListSize, cancellationToken);
        var latestComments = await _commentService.GetLatestCommentsAsync(ListSize, cancellationToken);

        var totalComments = await _unitOfWork.CommentRepository.GetTotalCountAsync(cancellationToken);
        var totalViews = await _unitOfWork.PostRepository.GetTotalViewCountAsync(cancellationToken);

        return new DashboardDTO
        {
            TotalPosts = firstPage.TotalCount,
            TotalComments = totalComments,
            TotalCategories = categories.Count,
            TotalViews = totalViews,

            MostRead = mostRead,
            LatestComments = latestComments,

            CategoryUsage = categories
                .Select(category => new CategoryUsageDTO
                {
                    CategoryId = category.Id,
                    Name = category.Name,
                    PostCount = category.PostCount
                })
                .OrderByDescending(usage => usage.PostCount)
                .ToList()
        };
    }
}
