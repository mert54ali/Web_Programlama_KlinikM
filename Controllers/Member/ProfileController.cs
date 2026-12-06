using KlinikM.Models;
using KlinikM.ViewModels.Member;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Member;

/// <summary>
/// Giriş yapan kullanıcının profil bilgilerini ve Yapay Zekâ Asistanı (MCP) erişim anahtarını
/// güvenli biçimde görüntüleyip yenileyebildiği denetleyici.
/// </summary>
[Authorize]
[Route("Profile")]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    /// <summary>
    /// Oturum sahibi kullanıcının profil bilgilerini ve MCP API anahtarını görüntüler.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var roles = await _userManager.GetRolesAsync(user);

        var model = new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Roles = roles.ToList(),
            McpApiKey = user.McpApiKey
        };

        return View(model);
    }

    /// <summary>
    /// Kullanıcı için kriptografik olarak güvenli yeni bir MCP hex erişim anahtarı üretip kaydeder.
    /// </summary>
    [HttpPost("RegenerateMcpKey")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegenerateMcpKey()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        user.McpApiKey = ApplicationUser.GenerateMcpApiKey();
        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            TempData["Error"] = "MCP erişim anahtarı yenilenirken bir hata oluştu.";
        }
        else
        {
            TempData["Success"] = "Yeni MCP erişim anahtarınız güvenli bir şekilde üretildi. Eski anahtar geçersiz kılındı.";
        }

        return RedirectToAction(nameof(Index));
    }
}
