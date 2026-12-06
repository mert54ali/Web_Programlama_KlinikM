using System.Security.Claims;
using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.Models;
using KlinikM.Services;
using KlinikM.ViewModels.Panel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Panel;

/// <summary>
/// Admin ve Veteriner hekimlerin ortak kullandığı randevu yönetim denetleyicisidir.
/// Admin tüm klinik randevularını, Veteriner ise yalnızca kendisine atanmış randevuları
/// IAppointmentService rol/sahiplik kontrolleri üzerinden yönetir.
/// </summary>
[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
[Route("Panel/Appointments")]
public class PanelAppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;

    public PanelAppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// Kullanıcının rolüne göre randevuları listeler ve isteğe bağlı durum filtresi uygular.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(AppointmentStatus? status = null)
    {
        var userId = GetCurrentUserId();
        var role = GetCurrentRole();

        var result = await _appointmentService.GetAppointmentsForUserAsync(userId, role);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Randevular yüklenemedi.";
            return View(new PanelAppointmentsViewModel { IsAdmin = User.IsInRole(RoleNames.Admin) });
        }

        var allAppointments = result.Data ?? new List<AppointmentDto>();
        var filtered = status.HasValue
            ? allAppointments.Where(a => a.Status == status.Value).ToList()
            : allAppointments;

        var viewModel = new PanelAppointmentsViewModel
        {
            IsAdmin = User.IsInRole(RoleNames.Admin),
            SelectedStatus = status,
            Appointments = filtered,
            TotalCount = allAppointments.Count,
            PendingCount = allAppointments.Count(a => a.Status == AppointmentStatus.Bekliyor),
            ApprovedCount = allAppointments.Count(a => a.Status == AppointmentStatus.Onaylandi),
            CompletedCount = allAppointments.Count(a => a.Status == AppointmentStatus.Tamamlandi),
            RejectedCount = allAppointments.Count(a => a.Status == AppointmentStatus.Reddedildi),
            CancelledCount = allAppointments.Count(a => a.Status == AppointmentStatus.Iptal)
        };

        return View(viewModel);
    }

    /// <summary>
    /// Bekliyor durumundaki randevuyu Onaylandı durumuna geçirir.
    /// </summary>
    [HttpPost("Approve/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, AppointmentStatus? returnStatus = null)
    {
        var result = await _appointmentService.ApproveAppointmentAsync(id, GetCurrentUserId(), GetCurrentRole());
        SetFeedback(result.IsSuccess, "Randevu onaylandı.", result.ErrorMessage);
        return RedirectToAction(nameof(Index), new { status = returnStatus });
    }

    /// <summary>
    /// Bekliyor durumundaki randevuyu Reddedildi durumuna geçirir.
    /// </summary>
    [HttpPost("Reject/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, AppointmentStatus? returnStatus = null)
    {
        var result = await _appointmentService.RejectAppointmentAsync(id, GetCurrentUserId(), GetCurrentRole());
        SetFeedback(result.IsSuccess, "Randevu reddedildi.", result.ErrorMessage);
        return RedirectToAction(nameof(Index), new { status = returnStatus });
    }

    /// <summary>
    /// Onaylandı durumundaki randevuya muayene notu girerek Tamamlandı yapar
    /// (veya Tamamlandı durumundaki randevunun muayene notunu günceller).
    /// </summary>
    [HttpPost("Complete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CompleteAppointmentViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault() ?? "Muayene notu geçersiz.";
            TempData["Error"] = firstError;
            return RedirectToAction(nameof(Index), new { status = model.ReturnStatus });
        }

        var result = await _appointmentService.CompleteAppointmentAsync(
            id,
            model.ExaminationNotes,
            GetCurrentUserId(),
            GetCurrentRole());

        SetFeedback(result.IsSuccess, "Muayene notu kaydedildi ve randevu tamamlandı.", result.ErrorMessage);
        return RedirectToAction(nameof(Index), new { status = model.ReturnStatus });
    }

    /// <summary>
    /// Bekliyor veya Onaylandı durumundaki randevuyu İptal eder.
    /// </summary>
    [HttpPost("Cancel/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, AppointmentStatus? returnStatus = null)
    {
        var result = await _appointmentService.CancelAppointmentAsync(id, GetCurrentUserId(), GetCurrentRole());
        SetFeedback(result.IsSuccess, "Randevu iptal edildi.", result.ErrorMessage);
        return RedirectToAction(nameof(Index), new { status = returnStatus });
    }

    /// <summary>
    /// Randevu kaydını veritabanından kalıcı olarak siler (yalnızca Admin rolüne açıktır).
    /// </summary>
    [HttpPost("Delete/{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, AppointmentStatus? returnStatus = null)
    {
        var result = await _appointmentService.DeleteAppointmentAsync(id);
        SetFeedback(result.IsSuccess, "Randevu kaydı silindi.", result.ErrorMessage);
        return RedirectToAction(nameof(Index), new { status = returnStatus });
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private string GetCurrentRole() =>
        User.IsInRole(RoleNames.Admin) ? RoleNames.Admin : RoleNames.Veteriner;

    private void SetFeedback(bool succeeded, string successMessage, string? errorMessage)
    {
        if (succeeded)
        {
            TempData["Success"] = successMessage;
        }
        else
        {
            TempData["Error"] = errorMessage ?? "İşlem gerçekleştirilemedi.";
        }
    }
}
