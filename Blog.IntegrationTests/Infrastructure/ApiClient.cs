using System.Net.Http.Headers;
using System.Net.Http.Json;
using Blog.Application.DTOs;

namespace Blog.IntegrationTests.Infrastructure;

/// <summary>
/// Testlerin API ile konusma bicimi. Amaci, senaryolarin HTTP ayrintilariyla
/// degil is diliyle yazilabilmesi: "Ayse giris yapar, bir yazi olusturur,
/// Mehmet onu silmeye calisir".
/// </summary>
internal sealed class ApiClient
{
    private readonly HttpClient _http;

    private const string Password = "Test-Parola-2026!";

    private ApiClient(HttpClient http) => _http = http;

    public static ApiClient Anonymous(BlogApiFactory factory) =>
        new(factory.CreateClient());

    /// <summary>Kayit olur, giris yapar ve token'i tasiyan bir istemci dondurur.</summary>
    public static async Task<ApiClient> SignedUpAs(
        BlogApiFactory factory,
        string email,
        string userName)
    {
        var http = factory.CreateClient();

        var register = await http.PostAsJsonAsync("/api/Auth/register", new RegisterRequest
        {
            FirstName = userName,
            LastName = "Testci",
            Email = email,
            UserName = userName,
            Password = Password,
            ConfirmPassword = Password
        });

        register.EnsureSuccessStatusCode();

        var login = await http.PostAsJsonAsync("/api/Auth/login", new LoginRequest
        {
            Email = email,
            Password = Password
        });

        login.EnsureSuccessStatusCode();

        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        var token = body?.Token
            ?? throw new InvalidOperationException($"'{email}' icin token alinamadi.");

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return new ApiClient(http);
    }

    /// <summary>
    /// Zaten kayitli bir kullanici icin YENI bir token alir. Rol degistikten
    /// sonra gerekir: rol iddiasi token uretilirken yazilir, sonradan
    /// eklenen bir rol eski token'da bulunmaz.
    /// </summary>
    public static async Task<ApiClient> SignedInAs(BlogApiFactory factory, string email)
    {
        var http = factory.CreateClient();

        var login = await http.PostAsJsonAsync("/api/Auth/login", new LoginRequest
        {
            Email = email,
            Password = Password
        });

        login.EnsureSuccessStatusCode();

        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        var token = body?.Token
            ?? throw new InvalidOperationException($"'{email}' icin token alinamadi.");

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return new ApiClient(http);
    }

    public Task<HttpResponseMessage> GetAsync(string url) => _http.GetAsync(url);

    public Task<HttpResponseMessage> PostAsync<T>(string url, T body) =>
        _http.PostAsJsonAsync(url, body);

    public Task<HttpResponseMessage> PutAsync<T>(string url, T body) =>
        _http.PutAsJsonAsync(url, body);

    public Task<HttpResponseMessage> DeleteAsync(string url) => _http.DeleteAsync(url);

    /// <summary>Yeni bir yazi olusturur ve kimligini dondurur.</summary>
    public async Task<int> CreatePostAsync(int categoryId, string title = "Test yazisi")
    {
        var response = await PostAsync("/api/Post", new CreatePostDTO
        {
            Title = title,
            Content = "Bu yazinin icerigi en az yirmi karakter uzunlugundadir.",
            Summary = "Testler icin olusturulmus kisa bir ozet.",
            CategoryId = categoryId
        });

        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<CreatedIdResponse>();
        return created?.Id ?? throw new InvalidOperationException("Yazi kimligi okunamadi.");
    }

    private sealed record CreatedIdResponse(int Id);
}
