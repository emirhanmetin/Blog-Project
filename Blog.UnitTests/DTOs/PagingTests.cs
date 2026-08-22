using Blog.Application.DTOs;

namespace Blog.UnitTests.DTOs;

/// <summary>
/// Sayfalama hesaplari. Bu tipler istemciden gelen degerleri dogrudan
/// aldiklari icin, sinir degerlerinin dogru davranmasi bir performans
/// meselesi olmanin yaninda bir guvenlik meselesidir: <c>pageSize=1000000</c>
/// gonderen bir istek veritabanini mesgul edebilmemelidir.
/// </summary>
public class PageRequestTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(1, 1)]
    [InlineData(7, 7)]
    public void Page_BirdenKucukDegerleriBireYukseltir(int gelen, int beklenen)
    {
        var request = new PageRequest { Page = gelen };

        Assert.Equal(beklenen, request.Page);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PageSize_GecersizDegerdeVarsayilanaDoner(int gelen)
    {
        var request = new PageRequest { PageSize = gelen };

        Assert.True(request.PageSize > 0);
        Assert.True(request.PageSize <= PageRequest.MaxPageSize);
    }

    [Fact]
    public void PageSize_UstSinirinUstunuKirpar()
    {
        var request = new PageRequest { PageSize = 1_000_000 };

        Assert.Equal(PageRequest.MaxPageSize, request.PageSize);
    }

    [Fact]
    public void PageSize_GecerliDegeriOlduguGibiKorur()
    {
        var request = new PageRequest { PageSize = 25 };

        Assert.Equal(25, request.PageSize);
    }

    [Theory]
    [InlineData(1, 10, 0)]
    [InlineData(2, 10, 10)]
    [InlineData(5, 9, 36)]
    public void Skip_AtlanacakKayitSayisiniDogruHesaplar(int page, int pageSize, int beklenen)
    {
        var request = new PageRequest { Page = page, PageSize = pageSize };

        Assert.Equal(beklenen, request.Skip);
    }

    [Fact]
    public void Skip_GecersizSayfaNumarasindaNegatifOlmaz()
    {
        var request = new PageRequest { Page = -10, PageSize = 10 };

        Assert.Equal(0, request.Skip);
    }
}

public class PagedResultTests
{
    private static PagedResult<string> Create(int page, int pageSize, int totalCount) =>
        PagedResult<string>.Create([], page, pageSize, totalCount);

    [Theory]
    [InlineData(100, 10, 10)]
    [InlineData(101, 10, 11)]  // artan bolme: son sayfa yarim olsa da sayilir
    [InlineData(9, 10, 1)]
    [InlineData(0, 10, 0)]
    public void TotalPages_YukariYuvarlar(int totalCount, int pageSize, int beklenen)
    {
        Assert.Equal(beklenen, Create(1, pageSize, totalCount).TotalPages);
    }

    [Fact]
    public void TotalPages_PageSizeSifirkenSifirBolmeHatasiVermez()
    {
        Assert.Equal(0, Create(1, 0, 100).TotalPages);
    }

    [Fact]
    public void IlkSayfada_OncekiSayfaYok()
    {
        var result = Create(page: 1, pageSize: 10, totalCount: 100);

        Assert.False(result.HasPrevious);
        Assert.True(result.HasNext);
    }

    [Fact]
    public void SonSayfada_SonrakiSayfaYok()
    {
        var result = Create(page: 10, pageSize: 10, totalCount: 100);

        Assert.True(result.HasPrevious);
        Assert.False(result.HasNext);
    }

    [Fact]
    public void OrtaSayfada_HerIkiYonDeVar()
    {
        var result = Create(page: 5, pageSize: 10, totalCount: 100);

        Assert.True(result.HasPrevious);
        Assert.True(result.HasNext);
    }

    [Fact]
    public void BosSonucta_HicbirYonYok()
    {
        var result = Create(page: 1, pageSize: 10, totalCount: 0);

        Assert.False(result.HasPrevious);
        Assert.False(result.HasNext);
        Assert.Empty(result.Items);
    }
}
