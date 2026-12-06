using KlinikM.DTOs;
using KlinikM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Api;

/// <summary>
/// Klinik M tarafından sunulan aktif veterinerlik hizmetlerini süre ve ücret bilgileriyle
/// dış istemcilere sunan REST API denetleyicisi.
/// </summary>
[Route("api/services")]
public class ServicesApiController : ApiControllerBase
{
    private readonly IClinicService _clinicService;

    public ServicesApiController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    /// <summary>
    /// Tüm aktif klinik hizmetlerini (süre ve güncel ücretleriyle birlikte) listeler.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ServiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ServiceDto>>> GetActiveServices()
    {
        var result = await _clinicService.GetAllServicesAsync(onlyActive: true);
        return FromResult(result);
    }
}
