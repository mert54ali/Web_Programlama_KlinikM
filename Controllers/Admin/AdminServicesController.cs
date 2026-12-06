using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.Services;
using KlinikM.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Admin;

/// <summary>
/// Admin panelinde klinikte sunulan veterinerlik hizmetlerinin tam CRUD (Liste, Ekle, Düzenle, Sil)
/// işlemlerini IClinicService üzerinden yürüten denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
[Route("Admin/Services")]
public class AdminServicesController : Controller
{
    private readonly IClinicService _clinicService;

    public AdminServicesController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    /// <summary>
    /// Tüm aktif ve pasif hizmetleri listeler.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var result = await _clinicService.GetAllServicesAsync();
        var services = result.IsSuccess && result.Data is not null ? result.Data : new List<ServiceDto>();
        return View(services);
    }

    /// <summary>
    /// Yeni hizmet oluşturma formunu gösterir.
    /// </summary>
    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View(new ServiceFormViewModel());
    }

    /// <summary>
    /// Doğrulanmış yeni hizmeti servis katmanı aracılığıyla kaydeder.
    /// </summary>
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateUpdateServiceDto
        {
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        };

        var result = await _clinicService.CreateServiceAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet eklenemedi.");
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.Name}' hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Mevcut bir hizmetin düzenleme formunu açar.
    /// </summary>
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _clinicService.GetServiceByIdAsync(id);
        if (!result.IsSuccess || result.Data is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Hizmet bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var model = new ServiceFormViewModel
        {
            Id = result.Data.Id,
            Name = result.Data.Name,
            Description = result.Data.Description,
            DurationMinutes = result.Data.DurationMinutes,
            Price = result.Data.Price,
            IsActive = result.Data.IsActive
        };

        return View(model);
    }

    /// <summary>
    /// Hizmet güncellemesini doğrular ve kaydeder.
    /// </summary>
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        var dto = new CreateUpdateServiceDto
        {
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        };

        var result = await _clinicService.UpdateServiceAsync(id, dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet güncellenemedi.");
            model.Id = id;
            return View(model);
        }

        TempData["Success"] = $"'{result.Data!.Name}' hizmeti başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Onay modalından gelen silme isteğini işler (randevu geçmişi varsa servis katmanı Conflict döner).
    /// </summary>
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _clinicService.DeleteServiceAsync(id);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.ErrorMessage ?? "Hizmet silinemedi.";
        }
        else
        {
            TempData["Success"] = "Hizmet başarıyla silindi.";
        }

        return RedirectToAction(nameof(Index));
    }
}
