using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Blog.IntegrationTests.Infrastructure;

/// <summary>
/// Uretim modelini SQLite'ta kurulabilir hale getirir.
/// </summary>
/// <remarks>
/// Entity yapilandirmalari <c>CreatedAt</c> icin
/// <c>HasDefaultValueSql("GETUTCDATE()")</c> kullaniyor. Bu SQL Server'a ozgu
/// bir fonksiyondur; SQLite'ta boyle bir fonksiyon yoktur ve EF, sutunu
/// "veritabani uretir" olarak isaretledigi icin INSERT sirasinda deger
/// gondermez — sonuc "no such function: GETUTCDATE" olur.
///
/// Cozum olarak varsayilan deger ifadesi test modelinden kaldiriliyor.
/// Boylece degeri BaseEntity'nin kendi baslangic degeri (DateTime.UtcNow)
/// saglar. Alternatif, uretim yapilandirmasindan GETUTCDATE()'i cikarmakti;
/// bu, gercek veritabaninda dogru olan bir seyi test kolayligi ugruna
/// bozmak olurdu.
/// </remarks>
internal sealed class SqliteModelCustomizer : RelationalModelCustomizer
{
    public SqliteModelCustomizer(ModelCustomizerDependencies dependencies)
        : base(dependencies)
    {
    }

    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        var properties = modelBuilder.Model
            .GetEntityTypes()
            .SelectMany(entityType => entityType.GetProperties());

        foreach (var property in properties)
        {
            if (property.GetDefaultValueSql() is not null)
                property.SetDefaultValueSql(null);
        }
    }
}
