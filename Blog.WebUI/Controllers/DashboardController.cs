using Blog.Application.Abstractions.Services;
using Blog.Application.Common.Identity;
using Blog.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blog.WebUI.Controllers;

/// <summary>
/// Yonetici panelinin ozet verisi.
/// </summary>
/// <remarks>
/// Rol bazli bir kapi: panele ya girilir ya girilmez. Kayit bazinda karar
/// veren sahiplik kurallarindan farkli oldugu icin kontrol burada, nitelikle
/// yapiliyor (bkz. Blog.Application/Services/DashboardService.cs).
///
/// Giris yapmamis bir istek 401, giris yapmis ama Admin olmayan bir istek
/// 403 alir — ikisi ayni sey degildir ve ikisi de teste baglidir.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>Toplam sayilar, en cok okunanlar, son yorumlar ve kategori dagilimi.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DashboardDTO>> Get(CancellationToken cancellationToken)
    {
        return Ok(await _dashboardService.GetAsync(cancellationToken));
    }
}
