using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.Services;
using KlinikM.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Admin;

/// <summary>
/// Admin panelinde Klinik M kurumsal bilgilerini (ad, adres, telefon ve çalışma saatleri)
/// görüntüleme ve güncelleme işlemlerini yöneten denetleyici.
/// </summary>
[Authorize(Roles = RoleNames.Admin)]
[Route("Admin/Clinic")]
public class AdminClinicController : Controller
{
    private readonly IClinicService _clinicService;

    public AdminClinicController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    /// <summary>
    /// Mevcut klinik bilgilerini düzenleme formuna yükler.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var result = await _clinicService.GetClinicInfoAsync();
        if (!result.IsSuccess || result.Data is null)
        {
            return View(new ClinicEditViewModel());
        }

        var model = new ClinicEditViewModel
        {
            Id = result.Data.Id,
            Name = result.Data.Name,
            Address = result.Data.Address,
            Phone = result.Data.Phone,
            OpeningTime = result.Data.OpeningTime,
            ClosingTime = result.Data.ClosingTime
        };

        return View(model);
    }

    /// <summary>
    /// Doğrulanmış klinik bilgilerini IClinicService üzerinden günceller.
    /// </summary>
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ClinicEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new ClinicInfoDto
        {
            Id = model.Id,
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone,
            OpeningTime = model.OpeningTime,
            ClosingTime = model.ClosingTime
        };

        var result = await _clinicService.UpdateClinicInfoAsync(dto);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Klinik bilgileri güncellenemedi.");
            return View(model);
        }

        TempData["Success"] = "Klinik bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
