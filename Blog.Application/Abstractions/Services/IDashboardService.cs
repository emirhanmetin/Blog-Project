using Blog.Application.DTOs;

namespace Blog.Application.Abstractions.Services;

/// <summary>
/// Yonetici panelinin ozet verisi.
/// </summary>
/// <remarks>
/// Ayri bir servis olmasinin sebebi, bu verinin var olan servislerin
/// hicbirine ait olmamasi: birden fazla toplulugu tek bir gorunumde
/// birlestiriyor. IPostService'e eklenseydi o arayuz "yazilarla ilgili
/// islemler" olmaktan cikip "yazilarla ilgili islemler ve bir de panel
/// ozeti" olurdu.
/// </remarks>
public interface IDashboardService
{
    Task<DashboardDTO> GetAsync(CancellationToken cancellationToken = default);
}
