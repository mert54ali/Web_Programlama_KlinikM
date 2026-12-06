using System.Security.Claims;
using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.Services;
using KlinikM.ViewModels.Panel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Panel;

/// <summary>
/// Admin ve Veteriner hekimlerin tüm evcil hayvanları görüntüleyip her hayvan için
/// aşı kayıtlarını (ekleme, düzenleme, silme ve geçmiş/yaklaşan aşı takvimi) yönetmesini sağlar.
/// </summary>
[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Veteriner}")]
[Route("Panel/Vaccines")]
public class PanelVaccinesController : Controller
{
    private readonly IPetService _petService;
    private readonly IVaccineService _vaccineService;

    public PanelVaccinesController(
        IPetService petService,
        IVaccineService vaccineService)
    {
        _petService = petService;
        _vaccineService = vaccineService;
    }

    /// <summary>
    /// Sisteme kayıtlı tüm evcil hayvanları arama filtresiyle birlikte listeler.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search = null)
    {
        var currentUserId = GetCurrentUserId();
        var petsResult = await _petService.GetPetsAsync(currentUserId, isAdminOrVet: true);
        var pets = petsResult.IsSuccess && petsResult.Data is not null
            ? petsResult.Data
            : new List<PetDto>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            pets = pets.Where(p =>
                p.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                p.Species.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                p.Breed.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                p.OwnerFullName.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                p.OwnerEmail.Contains(term, StringComparison.CurrentCultureIgnoreCase))
                .ToList();
        }

        return View(new PanelVaccinesIndexViewModel
        {
            Pets = pets,
            SearchTerm = search
        });
    }

    /// <summary>
    /// Seçilen evcil hayvanın geçmiş ve yaklaşan aşı takvimini (PetVaccineScheduleDto) gösterir.
    /// </summary>
    [HttpGet("Pet/{petId:int}")]
    public async Task<IActionResult> PetVaccines(int petId)
    {
        var result = await _vaccineService.GetPetVaccineScheduleAsync(
            petId,
            GetCurrentUserId(),
            isAdminOrVet: true);

        if (!result.IsSuccess || result.Data is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Evcil hayvan aşı takvimi yüklenemedi.";
            return RedirectToAction(nameof(Index));
        }

        return View(result.Data);
    }

    /// <summary>
    /// Belirli bir evcil hayvan için yeni aşı kaydı ekleme formunu açar.
    /// </summary>
    [HttpGet("Create/{petId:int}")]
    public async Task<IActionResult> Create(int petId)
    {
        var petResult = await _petService.GetPetByIdAsync(petId, GetCurrentUserId(), isAdminOrVet: true);
        if (!petResult.IsSuccess || petResult.Data is null)
        {
            TempData["Error"] = petResult.ErrorMessage ?? "Evcil hayvan bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var model = new VaccineFormViewModel
        {
            PetId = petResult.Data.Id,
            PetName = petResult.Data.Name,
            OwnerFullName = petResult.Data.OwnerFullName,
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today)
        };

        return View(model);
    }

    /// <summary>
    /// Doğrulanmış yeni aşı kaydını IVaccineService üzerinden ekler.
    /// </summary>
    [HttpPost("Create/{petId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId, VaccineFormViewModel model)
    {
        model.PetId = petId;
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

        var result = await _vaccineService.CreateVaccineRecordAsync(dto, GetCurrentUserId(), isAdminOrVet: true);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı eklenemedi.");
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.VaccineName}' aşı kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(PetVaccines), new { petId = model.PetId });
    }

    /// <summary>
    /// Mevcut bir aşı kaydını düzenleme formuna yükler.
    /// </summary>
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var currentUserId = GetCurrentUserId();
        var recordResult = await _vaccineService.GetVaccineRecordByIdAsync(id, currentUserId, isAdminOrVet: true);
        if (!recordResult.IsSuccess || recordResult.Data is null)
        {
            TempData["Error"] = recordResult.ErrorMessage ?? "Aşı kaydı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var record = recordResult.Data;
        var petResult = await _petService.GetPetByIdAsync(record.PetId, currentUserId, isAdminOrVet: true);

        var model = new VaccineFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            PetName = record.PetName,
            OwnerFullName = petResult.IsSuccess && petResult.Data is not null ? petResult.Data.OwnerFullName : string.Empty,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDueDate = record.NextDueDate,
            Notes = record.Notes
        };

        return View(model);
    }

    /// <summary>
    /// Mevcut aşı kaydındaki değişiklikleri doğrular ve kaydeder.
    /// </summary>
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccineFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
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

        var result = await _vaccineService.UpdateVaccineRecordAsync(id, dto, GetCurrentUserId(), isAdminOrVet: true);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı güncellenemedi.");
            model.Id = id;
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.VaccineName}' aşı kaydı güncellendi.";
        return RedirectToAction(nameof(PetVaccines), new { petId = model.PetId });
    }

    /// <summary>
    /// Seçilen aşı kaydını siler ve hayvanın aşı takvimine geri döner.
    /// </summary>
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int petId)
    {
        var result = await _vaccineService.DeleteVaccineRecordAsync(id, GetCurrentUserId(), isAdminOrVet: true);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Aşı kaydı silinemedi.";
        }
        else
        {
            TempData["Success"] = "Aşı kaydı silindi.";
        }

        return RedirectToAction(nameof(PetVaccines), new { petId });
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
}
