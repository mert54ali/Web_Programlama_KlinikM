using System.Security.Claims;
using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.Services;
using KlinikM.ViewModels.Admin;
using KlinikM.ViewModels.Panel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Panel;

/// <summary>
/// Giriş yapan veteriner hekimin yalnızca kendi haftalık müsaitlik saatlerini
/// görüntülemesini, yeni aralık eklemesini ve silmesini sağlayan denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Veteriner)]
[Route("Vet/Availability")]
public class VetAvailabilityController : Controller
{
    private readonly IVeterinarianService _veterinarianService;

    public VetAvailabilityController(IVeterinarianService veterinarianService)
    {
        _veterinarianService = veterinarianService;
    }

    /// <summary>
    /// Oturum sahibi veteriner hekimin mevcut müsaitlik saatlerini listeler.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var pageModel = await BuildOwnAvailabilityPageModelAsync(new AvailabilityFormViewModel());
        if (pageModel is null)
        {
            TempData["Error"] = "Hesabınıza tanımlı bir veteriner profili bulunamadı.";
            return RedirectToAction("Index", "VetDashboard");
        }

        return View(pageModel);
    }

    /// <summary>
    /// Yalnızca giriş yapan veteriner hekimin kendi profiline yeni müsaitlik saat aralığı ekler.
    /// </summary>
    [HttpPost("Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add([Bind(Prefix = "NewAvailability")] AvailabilityFormViewModel model)
    {
        var vetResult = await _veterinarianService.GetVeterinarianByUserIdAsync(GetCurrentUserId());
        if (!vetResult.IsSuccess || vetResult.Data is null)
        {
            TempData["Error"] = "Hesabınıza tanımlı bir veteriner profili bulunamadı.";
            return RedirectToAction("Index", "VetDashboard");
        }

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildOwnAvailabilityPageModelAsync(model);
            return View(nameof(Index), invalidModel);
        }

        var result = await _veterinarianService.AddAvailabilityAsync(new CreateAvailabilityDto
        {
            VeterinarianId = vetResult.Data.Id,
            DayOfWeek = model.DayOfWeek,
            StartTime = model.StartTime,
            EndTime = model.EndTime
        });

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Müsaitlik aralığı eklenemedi.");
            var errorModel = await BuildOwnAvailabilityPageModelAsync(model);
            return View(nameof(Index), errorModel);
        }

        TempData["Success"] = $"{result.Data!.DayNameTr} ({result.Data.StartTime:HH:mm} - {result.Data.EndTime:HH:mm}) çalışma aralığınız eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Giriş yapan veteriner hekimin yalnızca kendine ait müsaitlik kaydını siler.
    /// </summary>
    [HttpPost("Delete/{availabilityId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int availabilityId)
    {
        var vetResult = await _veterinarianService.GetVeterinarianByUserIdAsync(GetCurrentUserId());
        if (!vetResult.IsSuccess || vetResult.Data is null)
        {
            TempData["Error"] = "Hesabınıza tanımlı bir veteriner profili bulunamadı.";
            return RedirectToAction("Index", "VetDashboard");
        }

        // Güvenlik: vetResult.Data.Id geçilerek başka hekimin kaydını silmesi engellenir.
        var result = await _veterinarianService.DeleteAvailabilityAsync(availabilityId, vetResult.Data.Id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Müsaitlik kaydı silinemedi.";
        }
        else
        {
            TempData["Success"] = "Müsaitlik saat aralığı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<VeterinarianAvailabilitiesPageViewModel?> BuildOwnAvailabilityPageModelAsync(
        AvailabilityFormViewModel formModel)
    {
        var vetResult = await _veterinarianService.GetVeterinarianByUserIdAsync(GetCurrentUserId());
        if (!vetResult.IsSuccess || vetResult.Data is null)
        {
            return null;
        }

        var availResult = await _veterinarianService.GetAvailabilitiesAsync(vetResult.Data.Id);
        return new VeterinarianAvailabilitiesPageViewModel
        {
            Veterinarian = vetResult.Data,
            Availabilities = availResult.IsSuccess && availResult.Data is not null
                ? availResult.Data
                : new List<VeterinarianAvailabilityDto>(),
            NewAvailability = formModel
        };
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
