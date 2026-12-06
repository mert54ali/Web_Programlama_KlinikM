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
/// Üyelerin kendi evcil hayvanlarının (ve yetkili rollerin tüm hayvanların) geçmiş ve yaklaşan
/// aşı takvimini görüntüleyip tam CRUD işlemleri yapmasını sağlayan denetleyici.
/// </summary>
[Authorize]
[Route("Vaccines")]
public class VaccinesController : Controller
{
    private readonly IVaccineService _vaccineService;
    private readonly IPetService _petService;

    public VaccinesController(
        IVaccineService vaccineService,
        IPetService petService)
    {
        _vaccineService = vaccineService;
        _petService = petService;
    }

    /// <summary>
    /// Pet ID belirtilmeden gelinirse evcil hayvan listesine yönlendirir.
    /// </summary>
    [HttpGet("")]
    public IActionResult RedirectToPets()
    {
        return RedirectToAction("Index", "Pets");
    }

    /// <summary>
    /// Seçilen evcil hayvanın geçmiş ve yaklaşan aşı takvimini gösterir.
    /// Başka üyenin hayvan ID'si girildiğinde Forbid() döner.
    /// </summary>
    [HttpGet("{petId:int}")]
    public async Task<IActionResult> Index(int petId)
    {
        var result = await _vaccineService.GetPetVaccineScheduleAsync(
            petId,
            GetCurrentUserId(),
            IsAdminOrVet());

        if (!result.IsSuccess || result.Data is null)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            TempData["Error"] = result.ErrorMessage ?? "Aşı takvimi yüklenemedi.";
            return RedirectToAction("Index", "Pets");
        }

        return View(result.Data);
    }

    /// <summary>
    /// Seçilen evcil hayvan için yeni aşı kaydı ekleme formunu açar (IDOR kontrollü).
    /// </summary>
    [HttpGet("Create/{petId:int}")]
    public async Task<IActionResult> Create(int petId)
    {
        var petResult = await _petService.GetPetByIdAsync(petId, GetCurrentUserId(), IsAdminOrVet());
        if (!petResult.IsSuccess || petResult.Data is null)
        {
            if (petResult.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (petResult.ErrorType == ServiceErrorType.NotFound) return NotFound();

            TempData["Error"] = petResult.ErrorMessage ?? "Evcil hayvan bulunamadı.";
            return RedirectToAction("Index", "Pets");
        }

        var model = new MemberVaccineFormViewModel
        {
            PetId = petResult.Data.Id,
            PetName = petResult.Data.Name,
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today)
        };

        return View(model);
    }

    /// <summary>
    /// Yeni aşı kaydını IVaccineService yetki kurallarıyla kaydeder.
    /// </summary>
    [HttpPost("Create/{petId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId, MemberVaccineFormViewModel model)
    {
        model.PetId = petId;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateUpdateVaccineRecordDto
        {
            PetId = petId,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        };

        var result = await _vaccineService.CreateVaccineRecordAsync(
            dto,
            GetCurrentUserId(),
            IsAdminOrVet());

        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı eklenemedi.");
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.VaccineName}' aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { petId });
    }

    /// <summary>
    /// Mevcut aşı kaydını düzenleme formuna yükler. Başka üyenin kaydında Forbid() döner.
    /// </summary>
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vaccineService.GetVaccineRecordByIdAsync(id, GetCurrentUserId(), IsAdminOrVet());
        if (!result.IsSuccess || result.Data is null)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            TempData["Error"] = result.ErrorMessage ?? "Aşı kaydı yüklenemedi.";
            return RedirectToAction("Index", "Pets");
        }

        var record = result.Data;
        var model = new MemberVaccineFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            PetName = record.PetName,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDueDate = record.NextDueDate,
            Notes = record.Notes
        };

        return View(model);
    }

    /// <summary>
    /// Aşı kaydını doğrular ve günceller. Başka üyenin kaydında Forbid() döner.
    /// </summary>
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MemberVaccineFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateUpdateVaccineRecordDto
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        };

        var result = await _vaccineService.UpdateVaccineRecordAsync(
            id,
            dto,
            GetCurrentUserId(),
            IsAdminOrVet());

        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.VaccineName}' aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    /// <summary>
    /// Seçilen aşı kaydını siler. Başka üyenin kaydında Forbid() döner.
    /// </summary>
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int petId)
    {
        var result = await _vaccineService.DeleteVaccineRecordAsync(id, GetCurrentUserId(), IsAdminOrVet());
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            TempData["Error"] = result.ErrorMessage ?? "Aşı kaydı silinemedi.";
            return RedirectToAction(nameof(Index), new { petId });
        }

        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { petId });
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private bool IsAdminOrVet() =>
        User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Veteriner);
}
