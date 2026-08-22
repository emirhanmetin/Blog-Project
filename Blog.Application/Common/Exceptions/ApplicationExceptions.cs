namespace Blog.Application.Common.Exceptions;

/// <summary>
/// Application katmaninin basarisizligi ifade etme bicimi. Bu tipler HTTP
/// bilmez; sunum katmani (Blog.WebUI) bunlari kendi protokolune cevirir.
/// Boylece is kurallari bir web uygulamasindan bagimsiz test edilebilir.
/// </summary>
public abstract class ApplicationLayerException : Exception
{
    protected ApplicationLayerException(string message) : base(message) { }
}

/// <summary>Istenen kayit yok. Sunum katmani 404'e cevirir.</summary>
public sealed class NotFoundException : ApplicationLayerException
{
    public NotFoundException(string message) : base(message) { }

    public static NotFoundException For(string entityName, object key) =>
        new($"{entityName} with key '{key}' was not found.");
}

/// <summary>Mevcut durumla catisan bir islem (ornegin ayni slug). 409'a cevrilir.</summary>
public sealed class ConflictException : ApplicationLayerException
{
    public ConflictException(string message) : base(message) { }
}

/// <summary>Kimlik dogrulanmis ama bu kaynak icin yetki yok. 403'e cevrilir.</summary>
public sealed class ForbiddenAccessException : ApplicationLayerException
{
    public ForbiddenAccessException(string message = "You are not allowed to perform this operation.")
        : base(message) { }
}
