using System.Diagnostics;
using KlinikM.Data;
using KlinikM.Models;
using KlinikM.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Controllers;

/// <summary>
/// Klinik M karşılama sayfası, gizlilik sayfası ve genel hata görünümünü yöneten denetleyici.
/// </summary>
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var viewModel = new HomeViewModel
        {
            Clinic = await _context.ClinicInfos
                .AsNoTracking()
                .FirstOrDefaultAsync(),
            Services = await _context.Services
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Id)
                .ToListAsync(),
            Veterinarians = await _context.Veterinarians
                .AsNoTracking()
                .Where(v => v.IsActive)
                .OrderBy(v => v.Id)
                .ToListAsync()
        };

        return View(viewModel);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
