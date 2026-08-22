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
/// Yorum uzerindeki sahiplik ve moderasyon kurallari.
/// </summary>
/// <remarks>
/// Yorumlarda kural yazilardan farklidir ve bu fark bilinclidir:
/// bir yaziyi yalnizca sahibi ve Admin yonetir, ama bir yorumu SILME hakki
/// ucuncu bir kisiye daha verilir — yorumun altinda bulundugu yazinin sahibi.
/// Gerekce moderasyondur: yazar kendi yazisinin altindaki istenmeyen yorumu
/// temizleyebilmelidir. Ancak silmek ile DUZENLEMEK ayni sey degildir; yazi
/// sahibi baskasinin sozunu degistiremez. Asagidaki testler tam olarak bu
/// ayrimi korur.
/// </remarks>
public class CommentServiceAuthorizationTests
{
    private const string CommentAuthorId = "yorumcu-1";
    private const string PostAuthorId = "yazar-5";
    private const string StrangerId = "yabanci-9";

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICommentRepository _comments = Substitute.For<ICommentRepository>();
    private readonly IPostRepository _posts = Substitute.For<IPostRepository>();
    private readonly IUserLookupService _userLookup = Substitute.For<IUserLookupService>();

    public CommentServiceAuthorizationTests()
    {
        _unitOfWork.CommentRepository.Returns(_comments);
        _unitOfWork.PostRepository.Returns(_posts);

        _comments.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Entities.Comment(id: 1, authorId: CommentAuthorId, postId: 7));

        // Yorumun altinda bulundugu yazinin sahibi PostAuthorId.
        _posts.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Entities.Post(id: 7, authorId: PostAuthorId));
    }

    private CommentService CreateService(ICurrentUser currentUser) =>
        new(_unitOfWork, currentUser, _userLookup);

    private static UpdateCommentDTO ValidUpdate() =>
        new() { Content = "Duzenlenmis yorum metni." };

    // -----------------------------------------------------------------------
    // Duzenleme: yalnizca yorumun sahibi ve Admin
    // -----------------------------------------------------------------------

    [Fact]
    public async Task UpdateAsync_YorumSahibi_Basarili()
    {
        var service = CreateService(TestCurrentUser.Member(CommentAuthorId));

        await service.UpdateAsync(1, ValidUpdate());

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_Admin_Basarili()
    {
        var service = CreateService(TestCurrentUser.Admin("yonetici-1"));

        await service.UpdateAsync(1, ValidUpdate());

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_YaziSahibi_BaskasininYorumunuDUZENLEYEMEZ()
    {
        // Silebilir ama duzenleyemez: moderasyon hakki, baskasinin sozunu
        // degistirme hakki degildir.
        var service = CreateService(TestCurrentUser.Member(PostAuthorId));

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.UpdateAsync(1, ValidUpdate()));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_IlgisizKullanici_ForbiddenAccessException_Firlatir()
    {
        var service = CreateService(TestCurrentUser.Member(StrangerId));

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.UpdateAsync(1, ValidUpdate()));
    }

    [Fact]
    public async Task UpdateAsync_GirisYapmamisKullanici_ForbiddenAccessException_Firlatir()
    {
        var service = CreateService(TestCurrentUser.Anonymous());

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.UpdateAsync(1, ValidUpdate()));
    }

    // -----------------------------------------------------------------------
    // Silme: sahibi, Admin ve yazinin sahibi (moderasyon)
    // -----------------------------------------------------------------------

    [Fact]
    public async Task DeleteAsync_YorumSahibi_Basarili()
    {
        var service = CreateService(TestCurrentUser.Member(CommentAuthorId));

        await service.DeleteAsync(1);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_YaziSahibi_ModerasyonAmaciylaSilebilir()
    {
        var service = CreateService(TestCurrentUser.Member(PostAuthorId));

        await service.DeleteAsync(1);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_Admin_Basarili()
    {
        var service = CreateService(TestCurrentUser.Admin("yonetici-1"));

        await service.DeleteAsync(1);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_IlgisizKullanici_ForbiddenAccessException_Firlatir()
    {
        var service = CreateService(TestCurrentUser.Member(StrangerId));

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => service.DeleteAsync(1));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_YorumSoftDeleteIleIsaretlenir()
    {
        var comment = Entities.Comment(id: 1, authorId: CommentAuthorId, postId: 7);
        _comments.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(comment);

        var service = CreateService(TestCurrentUser.Member(CommentAuthorId));

        await service.DeleteAsync(1);

        Assert.True(comment.IsDeleted);
        _comments.DidNotReceive().Delete(Arg.Any<Comment>());
    }

    // -----------------------------------------------------------------------
    // Olusturma
    // -----------------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_YazarKimligiOturumdanGelir()
    {
        Comment? kaydedilen = null;
        await _comments.AddAsync(
            Arg.Do<Comment>(comment => kaydedilen = comment),
            Arg.Any<CancellationToken>());

        var service = CreateService(TestCurrentUser.Member(StrangerId));

        await service.CreateAsync(new CreateCommentDTO { Content = "Guzel yazi.", PostId = 7 });

        Assert.NotNull(kaydedilen);
        Assert.Equal(StrangerId, kaydedilen!.AuthorId);
    }

    [Fact]
    public async Task CreateAsync_OlmayanYazi_NotFoundException_Firlatir()
    {
        _posts.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((Post?)null);

        var service = CreateService(TestCurrentUser.Member(StrangerId));

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.CreateAsync(new CreateCommentDTO { Content = "Guzel yazi.", PostId = 404 }));
    }
}
