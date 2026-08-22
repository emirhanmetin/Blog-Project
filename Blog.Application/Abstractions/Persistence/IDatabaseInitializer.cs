namespace Blog.Application.Abstractions.Persistence;

/// <summary>
/// Uygulama acilisinda veritabanini kullanilabilir hale getirir
/// (migration + baslangic verisi). Program.cs'in DbContext, RoleManager
/// veya UserManager gibi Infrastructure tiplerini tanimasina gerek
/// kalmamasi icin vardir.
/// </summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
