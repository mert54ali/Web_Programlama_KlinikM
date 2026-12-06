using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Api;

/// <summary>
/// Yalnızca yöneticilere (Admin) açık, LINQ GroupBy tabanlı hizmet randevu ve ciro raporlama
/// REST API denetleyicisi.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
[Route("api/reports")]
public class ReportsApiController : ApiControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Hizmet türüne göre toplam randevu, tamamlanan randevu ve toplam ciro raporunu döner.
    /// İsteğe bağlı startDate ve endDate (yyyy-MM-dd) tarih aralığı filtreleri desteklenir.
    /// </summary>
    [HttpGet("revenue")]
    [ProducesResponseType(typeof(List<ServiceRevenueReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<ServiceRevenueReportDto>>> GetRevenueReport(
        [FromQuery] DateOnly? startDate = null,
        [FromQuery] DateOnly? endDate = null)
    {
        var result = await _reportService.GetServiceRevenueReportAsync(startDate, endDate);
        return FromResult(result);
    }
}
