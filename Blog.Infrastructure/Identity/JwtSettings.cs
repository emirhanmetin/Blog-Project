namespace Blog.Infrastructure.Identity;

/// <summary>
/// JWT yapilandirmasinin tipli karsiligi. Onceki surumde AuthController
/// dogrudan IConfiguration'a gidip string anahtarlarla okuma yapiyordu;
/// yazim hatasi calisma zamanina kadar fark edilmiyordu.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;
}
