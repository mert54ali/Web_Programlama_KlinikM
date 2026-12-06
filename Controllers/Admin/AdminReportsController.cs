using KlinikM.Data;
using KlinikM.Services;
using KlinikM.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Admin;

/// <summary>
/// Admin panelinde hizmet türüne göre randevu sayıları ve toplam ciro raporunu
/// isteğe bağlı tarih aralığı filtresiyle sunan denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
[Route("Admin/Reports")]
public class AdminReportsController : Controller
{
    private readonly IReportService _reportService;

    public AdminReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// IReportService üzerinden LINQ GroupBy tabanlı hizmet ciro raporunu getirir.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(DateOnly? startDate = null, DateOnly? endDate = null)
    {
        var viewModel = new ReportFilterViewModel
        {
            StartDate = startDate,
            EndDate = endDate
        };

        var result = await _reportService.GetServiceRevenueReportAsync(startDate, endDate);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Rapor hesaplanırken bir hata oluştu.";
            return View(viewModel);
        }

        viewModel.Rows = result.Data ?? new();
        return View(viewModel);
    }
}
