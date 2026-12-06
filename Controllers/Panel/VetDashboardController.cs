using System.Security.Claims;
using KlinikM.Data;
using KlinikM.Models;
using KlinikM.Services;
using KlinikM.ViewModels.Panel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Panel;

/// <summary>
/// Veteriner hekim paneli ana özet ekranını (kendi randevu istatistikleri, çalışma saatleri özeti
/// ve son randevular) sunan denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Veteriner)]
[Route("Vet")]
public class VetDashboardController : Controller
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;

    public VetDashboardController(
        IVeterinarianService veterinarianService,
        IAppointmentService appointmentService)
    {
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// Giriş yapan veteriner hekimin kendi özet panelini yükler.
    /// </summary>
    [HttpGet("")]
    [HttpGet("Dashboard")]
    public async Task<IActionResult> Index()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        var vetResult = await _veterinarianService.GetVeterinarianByUserIdAsync(currentUserId);
        var appointmentsResult = await _appointmentService.GetAppointmentsForUserAsync(currentUserId, RoleNames.Veteriner);

        var appointments = appointmentsResult.IsSuccess && appointmentsResult.Data is not null
            ? appointmentsResult.Data
            : new();

        var viewModel = new VetDashboardViewModel
        {
            Veterinarian = vetResult.IsSuccess ? vetResult.Data : null,
            TotalAppointmentsCount = appointments.Count,
            PendingAppointmentsCount = appointments.Count(a => a.Status == AppointmentStatus.Bekliyor),
            ApprovedAppointmentsCount = appointments.Count(a => a.Status == AppointmentStatus.Onaylandi),
            CompletedAppointmentsCount = appointments.Count(a => a.Status == AppointmentStatus.Tamamlandi),
            AvailabilityCount = vetResult.IsSuccess && vetResult.Data is not null
                ? vetResult.Data.Availabilities.Count
                : 0,
            RecentAppointments = appointments
                .OrderByDescending(a => a.AppointmentDateTime)
                .Take(5)
                .ToList()
        };

        return View(viewModel);
    }
}
