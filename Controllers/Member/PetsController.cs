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
/// Üyelerin kendi evcil hayvanlarını (ve yetkili rollerin klinikteki hayvanları)
/// IPetService IDOR koruması ve güvenli fotoğraf yükleme kurallarıyla yönetmesini sağlayan denetleyici.
/// </summary>
[Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin},{RoleNames.Veteriner}")]
[Route("Pets")]
public class PetsController : Controller
{
    private readonly IPetService _petService;

    public PetsController(IPetService petService)
    {
        _petService = petService;
    }

    /// <summary>
    /// Üyenin yalnızca kendi evcil hayvanlarını kartlar halinde listeler.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var result = await _petService.GetPetsAsync(GetCurrentUserId(), IsAdminOrVet());
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Evcil hayvanlar yüklenemedi.";
            return View(new List<PetDto>());
        }

        return View(result.Data ?? new List<PetDto>());
    }

    /// <summary>
    /// Yeni evcil hayvan ekleme formunu gösterir.
    /// </summary>
    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View(new PetFormViewModel());
    }

    /// <summary>
    /// Yeni evcil hayvan kaydını ve varsa fotoğraf dosyasını IPetService üzerinden kaydeder.
    /// </summary>
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateUpdatePetDto
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg
        };

        var result = await _petService.CreatePetAsync(
            dto,
            GetCurrentUserId(),
            IsAdminOrVet(),
            model.PhotoFile);

        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan eklenemedi.");
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.Name}' başarıyla evcil hayvanlarınıza eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Evcil hayvan düzenleme formunu açar. Başka üyenin hayvan ID'sinde Forbid() döner.
    /// </summary>
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _petService.GetPetByIdAsync(id, GetCurrentUserId(), IsAdminOrVet());
        if (!result.IsSuccess || result.Data is null)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            TempData["Error"] = result.ErrorMessage ?? "Evcil hayvan bilgisi yüklenemedi.";
            return RedirectToAction(nameof(Index));
        }

        var pet = result.Data;
        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath
        };

        return View(model);
    }

    /// <summary>
    /// Evcil hayvan bilgilerini ve isteğe bağlı yeni fotoğrafı doğrular ve günceller.
    /// </summary>
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateUpdatePetDto
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            RemovePhoto = model.RemovePhoto
        };

        var result = await _petService.UpdatePetAsync(
            id,
            dto,
            GetCurrentUserId(),
            IsAdminOrVet(),
            model.PhotoFile);

        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.Name}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Evcil hayvan kaydını ve diskteki fotoğrafını siler. Başka üyenin hayvanında Forbid() döner.
    /// </summary>
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.DeletePetAsync(id, GetCurrentUserId(), IsAdminOrVet());
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Forbidden) return Forbid();
            if (result.ErrorType == ServiceErrorType.NotFound) return NotFound();

            TempData["Error"] = result.ErrorMessage ?? "Evcil hayvan silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private bool IsAdminOrVet() =>
        User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Veteriner);
}
