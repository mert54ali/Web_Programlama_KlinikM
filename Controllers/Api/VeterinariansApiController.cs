using System.Globalization;
using KlinikM.DTOs;
using KlinikM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Api;

/// <summary>
/// Klinikte görev yapan aktif veteriner hekimleri, uzmanlık/hizmet filtreleriyle listeleyen
/// ve tek hekim detaylarını müsaitlik saatleriyle birlikte sunan REST API denetleyicisi.
/// </summary>
[Route("api/veterinarians")]
public class VeterinariansApiController : ApiControllerBase
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
    private readonly IVeterinarianService _veterinarianService;

    public VeterinariansApiController(IVeterinarianService veterinarianService)
    {
        _veterinarianService = veterinarianService;
    }

    /// <summary>
    /// Aktif veteriner hekimleri listeler. İsteğe bağlı olarak serviceId ve/veya specialty (uzmanlık)
    /// parametreleriyle LINQ üzerinden filtreleme yapılabilir.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<VeterinarianDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll(
        [FromQuery] int? serviceId = null,
        [FromQuery] string? specialty = null)
    {
        var result = serviceId.HasValue
            ? await _veterinarianService.GetVeterinariansByServiceAsync(serviceId.Value)
            : await _veterinarianService.GetActiveVeterinariansAsync();

        if (!result.IsSuccess || result.Data is null)
        {
            return FromResult(result);
        }

        var veterinarians = result.Data;

        // İsteğe bağlı uzmanlık alanı metin filtresi (Türkçe büyük/küçük harf duyarsız LINQ)
        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var term = specialty.Trim();
            veterinarians = veterinarians
                .Where(v =>
                    TurkishCulture.CompareInfo.IndexOf(v.Specialties, term, CompareOptions.IgnoreCase) >= 0 ||
                    v.Specialties.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Ok(veterinarians);
    }

    /// <summary>
    /// Belirtilen ID'ye sahip veteriner hekimin profil, hizmet ve haftalık müsaitlik detaylarını döner.
    /// </summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(VeterinarianDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinarianDto>> GetById(int id)
    {
        var result = await _veterinarianService.GetVeterinarianByIdAsync(id);
        return FromResult(result);
    }
}
