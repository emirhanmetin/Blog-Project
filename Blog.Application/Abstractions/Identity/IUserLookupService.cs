namespace Blog.Application.Abstractions.Identity;

/// <summary>
/// Kullanici kimliklerini goruntulenecek adlara cevirir. Yazi ve yorum
/// DTO'lari ham GUID yerine "Emirhan Metin" gosterebilsin diye vardir.
/// Toplu calisir: yazar basina ayri sorgu (N+1) atilmaz.
/// </summary>
public interface IUserLookupService
{
    Task<IReadOnlyDictionary<string, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken = default);
}
