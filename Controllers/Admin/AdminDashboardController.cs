using System.Security.Claims;
using KlinikM.Data;
using KlinikM.Models;
using KlinikM.Services;
using KlinikM.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Admin;

/// <summary>
/// Admin paneli ana özet ekranını (toplam hizmet, aktif hekim, bekleyen randevu, ciro ve son 5 randevu)
/// yalnızca ortak servis katmanı üzerinden besleyen denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
[Route("Admin")]
public class AdminDashboardController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IReportService _reportService;

    public AdminDashboardController(
        IClinicService clinicService,
        IVeterinarianService veterinarianService,
        IAppointmentService appointmentService,
        IPetService petService,
        IReportService reportService)
    {
        _clinicService = clinicService;
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
        _petService = petService;
        _reportService = reportService;
    }

    /// <summary>
    /// Yönetici özet kartlarını ve sisteme gelen son 5 randevuyu görüntüler.
    /// </summary>
    [HttpGet("")]
    [HttpGet("Dashboard")]
    public async Task<IActionResult> Index()
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        var clinicResult = await _clinicService.GetClinicInfoAsync();
        var servicesResult = await _clinicService.GetAllServicesAsync();
        var vetsResult = await _veterinarianService.GetAllVeterinariansAsync();
        var appointmentsResult = await _appointmentService.GetAppointmentsForUserAsync(currentUserId, RoleNames.Admin);
        var petsResult = await _petService.GetPetsAsync(currentUserId, isAdminOrVet: true);
        var reportResult = await _reportService.GetServiceRevenueReportAsync();

        var services = servicesResult.IsSuccess && servicesResult.Data is not null ? servicesResult.Data : new();
        var vets = vetsResult.IsSuccess && vetsResult.Data is not null ? vetsResult.Data : new();
        var appointments = appointmentsResult.IsSuccess && appointmentsResult.Data is not null ? appointmentsResult.Data : new();
        var pets = petsResult.IsSuccess && petsResult.Data is not null ? petsResult.Data : new();
        var revenueRows = reportResult.IsSuccess && reportResult.Data is not null ? reportResult.Data : new();

        var viewModel = new AdminDashboardViewModel
        {
            Clinic = clinicResult.IsSuccess ? clinicResult.Data : null,
            TotalServicesCount = services.Count,
            ActiveServicesCount = services.Count(s => s.IsActive),
            TotalVeterinariansCount = vets.Count,
            ActiveVeterinariansCount = vets.Count(v => v.IsActive),
            TotalAppointmentsCount = appointments.Count,
            PendingAppointmentsCount = appointments.Count(a => a.Status == AppointmentStatus.Bekliyor),
            TotalPetsCount = pets.Count,
            TotalRevenue = revenueRows.Sum(r => r.TotalRevenue),
            RecentAppointments = appointments
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .Take(5)
                .ToList()
        };

        return View(viewModel);
    }
}
