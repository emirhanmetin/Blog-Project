namespace Blog.Application.Abstractions.Persistence;

/// <summary>
/// Tek bir is islemi icindeki tum repository'leri ayni veri baglamiyla
/// bir araya getirir ve degisiklikleri tek noktadan kalici kilar.
/// </summary>
/// <remarks>
/// IAsyncDisposable bilincli olarak uygulanmiyor: altta yatan DbContext'in
/// yasam dongusu DI konteynerine aittir (scoped). Sahibi olunmayan bir
/// kaynagi dispose etmek, ayni scope'ta sonradan calisacak kodun elinden
/// context'i almak demektir.
/// </remarks>
public interface IUnitOfWork
{
    IPostRepository PostRepository { get; }
    ICommentRepository CommentRepository { get; }
    ICategoryRepository CategoryRepository { get; }

    /// <summary>Etkilenen satir sayisini dondurur.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
