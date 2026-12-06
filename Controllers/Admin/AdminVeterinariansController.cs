using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.Services;
using KlinikM.ViewModels.Admin;
using KlinikM.ViewModels.Panel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Admin;

/// <summary>
/// Admin panelinde veteriner hekimlerin CRUD işlemlerini, Identity hesap açılışını,
/// hizmet atamalarını ve hekim bazlı haftalık müsaitlik yönetimini üstlenen denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
[Route("Admin/Veterinarians")]
public class AdminVeterinariansController : Controller
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;

    public AdminVeterinariansController(
        IVeterinarianService veterinarianService,
        IClinicService clinicService)
    {
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
    }

    /// <summary>
    /// Tüm veteriner hekimleri, verebildikleri hizmetleri ve müsaitlik özetleriyle listeler.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var result = await _veterinarianService.GetAllVeterinariansAsync();
        var vets = result.IsSuccess && result.Data is not null ? result.Data : new List<VeterinarianDto>();
        return View(vets);
    }

    /// <summary>
    /// Yeni veteriner ekleme formunu çoklu hizmet checkbox listesiyle birlikte hazırlar.
    /// </summary>
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianCreateViewModel
        {
            AvailableServices = await LoadServiceCheckboxesAsync(new List<int>())
        };

        return View(model);
    }

    /// <summary>
    /// Yeni veteriner hekim ve ilişkili ApplicationUser (Veteriner rolünde) hesabını oluşturur.
    /// Şifre boş bırakılırsa varsayılan "sau" şifresi atanır.
    /// </summary>
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailableServices = await LoadServiceCheckboxesAsync(model.SelectedServiceIds);
            return View(model);
        }

        var passwordToUse = string.IsNullOrWhiteSpace(model.Password) ? "sau" : model.Password;

        var dto = new CreateUpdateVeterinarianDto
        {
            FullName = model.FullName,
            Title = model.Title,
            Specialties = model.Specialties,
            Email = model.Email,
            Password = passwordToUse,
            IsActive = model.IsActive,
            ServiceIds = model.SelectedServiceIds ?? new List<int>()
        };

        var result = await _veterinarianService.CreateVeterinarianAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner hekim oluşturulamadı.");
            model.AvailableServices = await LoadServiceCheckboxesAsync(model.SelectedServiceIds);
            return View(model);
        }

        TempData["Success"] = $"{result.Data!.Title} {result.Data.FullName} ve giriş hesabı ({result.Data.Email}) başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Mevcut veteriner hekimin profil bilgilerini ve seçili hizmetlerini düzenleme formuna yükler.
    /// </summary>
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _veterinarianService.GetVeterinarianByIdAsync(id);
        if (!result.IsSuccess || result.Data is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var vet = result.Data;
        var model = new VeterinarianEditViewModel
        {
            Id = vet.Id,
            Email = vet.Email,
            FullName = vet.FullName,
            Title = vet.Title,
            Specialties = vet.Specialties,
            IsActive = vet.IsActive,
            SelectedServiceIds = vet.ServiceIds,
            AvailableServices = await LoadServiceCheckboxesAsync(vet.ServiceIds)
        };

        return View(model);
    }

    /// <summary>
    /// Veteriner hekimin bilgilerini ve verebildiği hizmet eşleştirmelerini günceller.
    /// </summary>
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.AvailableServices = await LoadServiceCheckboxesAsync(model.SelectedServiceIds);
            return View(model);
        }

        var dto = new CreateUpdateVeterinarianDto
        {
            FullName = model.FullName,
            Title = model.Title,
            Specialties = model.Specialties,
            IsActive = model.IsActive,
            ServiceIds = model.SelectedServiceIds ?? new List<int>()
        };

        var result = await _veterinarianService.UpdateVeterinarianAsync(id, dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner hekim güncellenemedi.");
            model.Id = id;
            model.AvailableServices = await LoadServiceCheckboxesAsync(model.SelectedServiceIds);
            return View(model);
        }

        TempData["Success"] = $"{result.Data!.Title} {result.Data.FullName} bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Veteriner hekim kaydını siler (randevusu varsa servis Conflict hatası döner).
    /// </summary>
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _veterinarianService.DeleteVeterinarianAsync(id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Veteriner hekim silinemedi.";
        }
        else
        {
            TempData["Success"] = "Veteriner hekim kaydı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Seçilen veteriner hekime özel haftalık çalışma/müsaitlik saatleri sayfasını açar.
    /// </summary>
    [HttpGet("{id:int}/Availabilities")]
    public async Task<IActionResult> Availabilities(int id)
    {
        var pageModel = await BuildAvailabilitiesPageModelAsync(id, new AvailabilityFormViewModel());
        if (pageModel is null)
        {
            TempData["Error"] = "Veteriner hekim bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        return View(pageModel);
    }

    /// <summary>
    /// Seçilen hekim için yeni haftalık müsaitlik aralığı ekler (çakışma kontrolü servis katmanında yapılır).
    /// </summary>
    [HttpPost("{id:int}/Availabilities/Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(
        int id,
        [Bind(Prefix = "NewAvailability")] AvailabilityFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var invalidPageModel = await BuildAvailabilitiesPageModelAsync(id, model);
            if (invalidPageModel is null)
            {
                TempData["Error"] = "Veteriner hekim bulunamadı.";
                return RedirectToAction(nameof(Index));
            }

            return View(nameof(Availabilities), invalidPageModel);
        }

        var result = await _veterinarianService.AddAvailabilityAsync(new CreateAvailabilityDto
        {
            VeterinarianId = id,
            DayOfWeek = model.DayOfWeek,
            StartTime = model.StartTime,
            EndTime = model.EndTime
        });

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Müsaitlik kaydı eklenemedi.");
            var errorPageModel = await BuildAvailabilitiesPageModelAsync(id, model);
            if (errorPageModel is null)
            {
                TempData["Error"] = "Veteriner hekim bulunamadı.";
                return RedirectToAction(nameof(Index));
            }

            return View(nameof(Availabilities), errorPageModel);
        }

        TempData["Success"] = $"{result.Data!.DayNameTr} ({result.Data.StartTime:HH:mm} - {result.Data.EndTime:HH:mm}) müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Availabilities), new { id });
    }

    /// <summary>
    /// Seçilen hekimin belirli bir müsaitlik saat aralığını siler.
    /// </summary>
    [HttpPost("{id:int}/Availabilities/Delete/{availabilityId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int availabilityId)
    {
        var result = await _veterinarianService.DeleteAvailabilityAsync(availabilityId, id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Müsaitlik kaydı silinemedi.";
        }
        else
        {
            TempData["Success"] = "Müsaitlik kaydı silindi.";
        }

        return RedirectToAction(nameof(Availabilities), new { id });
    }

    private async Task<List<ServiceCheckboxItem>> LoadServiceCheckboxesAsync(List<int>? selectedIds)
    {
        var selectedSet = (selectedIds ?? new List<int>()).ToHashSet();
        var servicesResult = await _clinicService.GetAllServicesAsync();
        var services = servicesResult.IsSuccess && servicesResult.Data is not null
            ? servicesResult.Data
            : new List<ServiceDto>();

        return services.Select(s => new ServiceCheckboxItem
        {
            Id = s.Id,
            Name = s.Name,
            DurationMinutes = s.DurationMinutes,
            Price = s.Price,
            IsActive = s.IsActive,
            IsSelected = selectedSet.Contains(s.Id)
        }).ToList();
    }

    private async Task<VeterinarianAvailabilitiesPageViewModel?> BuildAvailabilitiesPageModelAsync(
        int veterinarianId,
        AvailabilityFormViewModel formModel)
    {
        var vetResult = await _veterinarianService.GetVeterinarianByIdAsync(veterinarianId);
        if (!vetResult.IsSuccess || vetResult.Data is null)
        {
            return null;
        }

        var availResult = await _veterinarianService.GetAvailabilitiesAsync(veterinarianId);
        return new VeterinarianAvailabilitiesPageViewModel
        {
            Veterinarian = vetResult.Data,
            Availabilities = availResult.IsSuccess && availResult.Data is not null
                ? availResult.Data
                : new List<VeterinarianAvailabilityDto>(),
            NewAvailability = formModel
        };
    }
}
