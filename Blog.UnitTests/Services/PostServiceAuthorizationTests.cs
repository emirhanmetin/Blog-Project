using Blog.Application.Abstractions.Identity;
using Blog.Application.Abstractions.Persistence;
using Blog.Application.Common.Exceptions;
using Blog.Application.DTOs;
using Blog.Application.Services;
using Blog.Domain.Entities;
using Blog.UnitTests.TestSupport;
using NSubstitute;

namespace Blog.UnitTests.Services;

/// <summary>
/// Yazi uzerindeki sahiplik kurallari.
/// </summary>
/// <remarks>
/// Bu dosyanin varlik sebebi somut bir guvenlik acigidir: onceki surumde
/// guncelleme ve silme uclari yalnizca <c>[Authorize]</c> ile korunuyordu.
/// <c>[Authorize]</c> "kim oldugunu biliyorum" der, "bunu yapmaya hakkin var"
/// demez — dolayisiyla giris yapan herkes baskasinin yazisini silebiliyordu
/// (OWASP: Broken Object Level Authorization). Kural kodda duzeltildi;
/// buradaki testler bir daha sessizce geri gelmesini engeller.
/// </remarks>
public class PostServiceAuthorizationTests
{
    private const string OwnerId = "yazar-1";
    private const string OtherUserId = "yabanci-2";

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPostRepository _posts = Substitute.For<IPostRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly IUserLookupService _userLookup = Substitute.For<IUserLookupService>();

    public PostServiceAuthorizationTests()
    {
        _unitOfWork.PostRepository.Returns(_posts);
        _unitOfWork.CategoryRepository.Returns(_categories);

        // Var olan bir yazi ve var olan bir kategori: testlerin konusu
        // "kayit var mi" degil, "yetki var mi".
        _posts.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Entities.Post(id: 1, authorId: OwnerId));
        _categories.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Entities.Category());
        _posts.SlugExistsAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(false);
    }

    private PostService CreateService(ICurrentUser currentUser) =>
        new(_unitOfWork, currentUser, _userLookup);

    private static UpdatePostDTO ValidUpdate() => new()
    {
        Title = "Guncellenmis baslik",
        Content = "Guncellenmis icerik en az yirmi karakter uzunlugundadir.",
        Summary = "Guncellenmis ozet metni.",
        CategoryId = 1
    };

    // -----------------------------------------------------------------------
    // Guncelleme
    // -----------------------------------------------------------------------

    [Fact]
    public async Task UpdateAsync_BaskasininYazisi_ForbiddenAccessException_Firlatir()
    {
        var service = CreateService(TestCurrentUser.Member(OtherUserId));

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.UpdateAsync(1, ValidUpdate()));
    }

    [Fact]
    public async Task UpdateAsync_BaskasininYazisi_DegisiklikleriKAYDETMEZ()
    {
        var service = CreateService(TestCurrentUser.Member(OtherUserId));

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.UpdateAsync(1, ValidUpdate()));

        // Istisna firlatilmasi tek basina yeterli degil: yetki kontrolunun
        // yazma isleminden ONCE calistigini da dogrulamak gerekir.
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        _posts.DidNotReceive().Update(Arg.Any<Post>());
    }

    [Fact]
    public async Task UpdateAsync_KendiYazisi_Basarili()
    {
        var service = CreateService(TestCurrentUser.Member(OwnerId));

        await service.UpdateAsync(1, ValidUpdate());

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_Admin_BaskasininYazisiniGuncelleyebilir()
    {
        var service = CreateService(TestCurrentUser.Admin("yonetici-9"));

        await service.UpdateAsync(1, ValidUpdate());

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_GirisYapmamisKullanici_ForbiddenAccessException_Firlatir()
    {
        var service = CreateService(TestCurrentUser.Anonymous());

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.UpdateAsync(1, ValidUpdate()));
    }

    // -----------------------------------------------------------------------
    // Silme
    // -----------------------------------------------------------------------

    [Fact]
    public async Task DeleteAsync_BaskasininYazisi_ForbiddenAccessException_Firlatir()
    {
        var service = CreateService(TestCurrentUser.Member(OtherUserId));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => service.DeleteAsync(1));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_KendiYazisi_SoftDeleteIleIsaretlenir()
    {
        var post = Entities.Post(id: 1, authorId: OwnerId);
        _posts.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(post);

        var service = CreateService(TestCurrentUser.Member(OwnerId));

        await service.DeleteAsync(1);

        // Kayit fiziksel olarak silinmiyor, isaretleniyor.
        Assert.True(post.IsDeleted);
        _posts.DidNotReceive().Delete(Arg.Any<Post>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_Admin_BaskasininYazisiniSilebilir()
    {
        var service = CreateService(TestCurrentUser.Admin("yonetici-9"));

        await service.DeleteAsync(1);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_OlmayanYazi_NotFoundException_Firlatir()
    {
        _posts.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((Post?)null);

        var service = CreateService(TestCurrentUser.Member(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(1));
    }

    // -----------------------------------------------------------------------
    // Olusturma
    // -----------------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_YazarKimligiIstekGovdesindenDEGIL_OturumdanGelir()
    {
        Post? kaydedilen = null;
        await _posts.AddAsync(Arg.Do<Post>(post => kaydedilen = post), Arg.Any<CancellationToken>());

        var service = CreateService(TestCurrentUser.Member(OwnerId));

        await service.CreateAsync(new CreatePostDTO
        {
            Title = "Yeni yazi",
            Content = "Yeni yazinin icerigi en az yirmi karakter uzunlugundadir.",
            Summary = "Yeni yazinin ozeti.",
            CategoryId = 1
        });

        // CreatePostDTO'da AuthorId alani bilincli olarak yok; olsaydi bile
        // servis onu okumazdi. Kimlik dogrulanmis oturumdan gelir.
        Assert.NotNull(kaydedilen);
        Assert.Equal(OwnerId, kaydedilen!.AuthorId);
    }

    [Fact]
    public async Task CreateAsync_GirisYapmamisKullanici_ForbiddenAccessException_Firlatir()
    {
        var service = CreateService(TestCurrentUser.Anonymous());

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.CreateAsync(new CreatePostDTO
            {
                Title = "Yeni yazi",
                Content = "Yeni yazinin icerigi en az yirmi karakter uzunlugundadir.",
                Summary = "Yeni yazinin ozeti.",
                CategoryId = 1
            }));
    }

    [Fact]
    public async Task CreateAsync_OlmayanKategori_NotFoundException_Firlatir()
    {
        _categories.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((Category?)null);

        var service = CreateService(TestCurrentUser.Member(OwnerId));

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.CreateAsync(new CreatePostDTO
            {
                Title = "Yeni yazi",
                Content = "Yeni yazinin icerigi en az yirmi karakter uzunlugundadir.",
                Summary = "Yeni yazinin ozeti.",
                CategoryId = 999
            }));
    }
}
