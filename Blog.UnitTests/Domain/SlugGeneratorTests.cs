using Blog.Domain.Common;

namespace Blog.UnitTests.Domain;

/// <summary>
/// Slug uretimi. Slug istemciden alinmayip sunucuda uretildigi icin bu sinif
/// her yazinin adresini belirler; hatasi dogrudan kirik URL demektir.
/// </summary>
public class SlugGeneratorTests
{
    [Theory]
    [InlineData("Merhaba Dunya", "merhaba-dunya")]
    [InlineData("ASP.NET Core ile REST API", "asp-net-core-ile-rest-api")]
    [InlineData("  bastaki ve sondaki bosluklar  ", "bastaki-ve-sondaki-bosluklar")]
    [InlineData("cok     fazla     bosluk", "cok-fazla-bosluk")]
    public void Generate_BosluklariVeNoktalamayiTireyeCevirir(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, SlugGenerator.Generate(girdi));
    }

    [Theory]
    [InlineData("Çğıöşü", "cgiosu")]
    [InlineData("ÇĞİÖŞÜ", "cgiosu")]
    [InlineData("Yazılım Mühendisliği", "yazilim-muhendisligi")]
    [InlineData("İstanbul'da Güzel Bir Gün", "istanbul-da-guzel-bir-gun")]
    public void Generate_TurkceKarakterleriSadeKarsiliklarinaIndirir(string girdi, string beklenen)
    {
        // Buyuk I / kucuk i sorunu Turkce'ye ozgudur ve ToLowerInvariant tek
        // basina cozmez; bu yuzden acik bir eslesme tablosu kullaniliyor.
        Assert.Equal(beklenen, SlugGenerator.Generate(girdi));
    }

    [Theory]
    [InlineData("Café Münchén", "cafe-munchen")]
    [InlineData("Señor Ñandú", "senor-nandu")]
    public void Generate_AksanliLatinHarfleriniSadelestirir(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, SlugGenerator.Generate(girdi));
    }

    [Theory]
    [InlineData("!!!")]
    [InlineData("---")]
    [InlineData("...")]
    public void Generate_YalnizcaNoktalamaIcerenBaslikIcinYedekDegerDondurur(string girdi)
    {
        // Bos bir slug URL'i kirar; bu yuzden bos donmek yerine "post" donuyor.
        Assert.Equal("post", SlugGenerator.Generate(girdi));
    }

    [Fact]
    public void Generate_SonucBastaVeyaSondaTireIcermez()
    {
        var slug = SlugGenerator.Generate("!! Dikkat: onemli duyuru !!");

        Assert.False(slug.StartsWith('-'), $"Slug tire ile baslamamali: '{slug}'");
        Assert.False(slug.EndsWith('-'), $"Slug tire ile bitmemeli: '{slug}'");
    }

    [Fact]
    public void Generate_SonucYalnizcaKucukHarfRakamVeTireIcerir()
    {
        var slug = SlugGenerator.Generate("Büyük HARFLER, Noktalama! ve 2026 Yılı");

        Assert.All(slug, character =>
            Assert.True(
                char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-',
                $"Beklenmeyen karakter: '{character}' (slug: '{slug}')"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Generate_BosGirdiyiReddeder(string girdi)
    {
        Assert.Throws<ArgumentException>(() => SlugGenerator.Generate(girdi));
    }

    [Fact]
    public void Generate_NullGirdiyiReddeder()
    {
        // ArgumentNullException, ArgumentException'in alt tipidir; ayri
        // dogrulanmasinin sebebi Assert.Throws'un tam tip eslesmesi istemesi.
        Assert.Throws<ArgumentNullException>(() => SlugGenerator.Generate(null!));
    }
}
