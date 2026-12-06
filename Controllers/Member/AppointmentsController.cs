using System.Globalization;
using System.Security.Claims;
using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Services;
using KlinikM.ViewModels.Member;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Member;

/// <summary>
/// Üyelerin kendi randevularını görüntülemesi, muayene notlarını incelemesi,
/// dinamik AJAX slot seçimiyle yeni randevu oluşturması ve iptal etmesini sağlayan denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Uye)]
[Route("Appointments")]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IClinicService _clinicService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IClinicService clinicService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _clinicService = clinicService;
    }

    /// <summary>
    /// Üyenin yalnızca kendisine ait randevularını listeler ("Randevularım").
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var result = await _appointmentService.GetAppointmentsForUserAsync(GetCurrentUserId(), RoleNames.Uye);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Randevularınız yüklenemedi.";
            return View(new List<AppointmentDto>());
        }

        return View(result.Data ?? new List<AppointmentDto>());
    }

    /// <summary>
    /// Dinamik AJAX slot seçimiyle "Randevu Al" ekranını hazırlar.
    /// </summary>
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var model = new AppointmentCreateViewModel
        {
            SelectedDate = DateOnly.FromDateTime(DateTime.Today)
        };

        await PopulateDropdownsAsync(model);
        return View(model);
    }

    /// <summary>
    /// jQuery AJAX tarafından çağrılarak seçilen hizmet ve tarih için uygun veteriner hekimleri
    /// ve boş randevu başlangıç saatlerini JSON formatında döner.
    /// </summary>
    [HttpGet("GetAvailableSlots")]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, DateOnly date)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { success = false, message = "Lütfen geçerli bir hizmet seçiniz." });
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, date);
        if (!result.IsSuccess)
        {
            var statusCode = result.ErrorType == ServiceErrorType.NotFound ? 404 : 400;
            return StatusCode(statusCode, new
            {
                success = false,
                message = result.ErrorMessage ?? "Uygun saatler hesaplanamadı."
            });
        }

        var slots = (result.Data ?? new List<AvailableSlotDto>()).Select(s => new
        {
            veterinarianId = s.VeterinarianId,
            veterinarianFullName = s.VeterinarianFullName,
            veterinarianTitle = s.VeterinarianTitle,
            date = s.Date.ToString("yyyy-MM-dd"),
            availableStartTimes = s.FormattedStartTimes
        });

        return Ok(new { success = true, slots });
    }

    /// <summary>
    /// Seçilen hayvan, hizmet, hekim ve tarih/saat ile çakışma kontrollü randevu oluşturur.
    /// </summary>
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        if (!TimeOnly.TryParseExact(model.SelectedTime.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTime))
        {
            ModelState.AddModelError(nameof(model.SelectedTime), "Lütfen geçerli bir saat seçiniz.");
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        var dto = new CreateAppointmentDto
        {
            PetId = model.PetId,
            ServiceId = model.ServiceId,
            VeterinarianId = model.VeterinarianId,
            AppointmentDateTime = model.SelectedDate.ToDateTime(parsedTime)
        };

        var result = await _appointmentService.CreateAppointmentAsync(dto, GetCurrentUserId(), isAdmin: false);
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            await PopulateDropdownsAsync(model);
            return View(model);
        }

        TempData["Success"] =
            $"{result.Data!.AppointmentDateTime:dd.MM.yyyy HH:mm} tarihli '{result.Data.ServiceName}' randevunuz " +
            $"'Bekliyor' durumunda oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Üyenin yalnızca kendine ait Bekliyor veya Onaylandı durumundaki randevusunu iptal eder.
    /// Başkasının randevusunu iptal etme girişiminde Forbid() döner.
    /// </summary>
    [HttpPost("Cancel/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointmentService.CancelAppointmentAsync(id, GetCurrentUserId(), RoleNames.Uye);
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            TempData["Error"] = result.ErrorMessage ?? "Randevu iptal edilemedi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Randevunuz başarıyla iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdownsAsync(AppointmentCreateViewModel model)
    {
        var petsResult = await _petService.GetPetsAsync(GetCurrentUserId(), isAdminOrVet: false);
        var servicesResult = await _clinicService.GetAllServicesAsync(onlyActive: true);

        model.Pets = petsResult.IsSuccess && petsResult.Data is not null
            ? petsResult.Data
            : new List<PetDto>();

        model.Services = servicesResult.IsSuccess && servicesResult.Data is not null
            ? servicesResult.Data
            : new List<ServiceDto>();
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
