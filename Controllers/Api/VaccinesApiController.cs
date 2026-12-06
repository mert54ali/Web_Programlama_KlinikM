using KlinikM.DTOs;
using KlinikM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Api;

/// <summary>
/// Belirli bir evcil hayvanın geçmiş ve yaklaşan aşı takvimini IDOR güvenlik kontrolleriyle
/// sunan REST API denetleyicisi.
/// </summary>
[Authorize]
[Route("api/pets/{petId:int}/vaccines")]
public class VaccinesApiController : ApiControllerBase
{
    private readonly IVaccineService _vaccineService;

    public VaccinesApiController(IVaccineService vaccineService)
    {
        _vaccineService = vaccineService;
    }

    /// <summary>
    /// Seçilen evcil hayvanın geçmiş ve yaklaşan aşı takvimini (PetVaccineScheduleDto) döner.
    /// Üye yalnızca kendi hayvanına erişebilir; başkasının hayvanında 403, yoksa 404 döner.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PetVaccineScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PetVaccineScheduleDto>> GetSchedule(int petId)
    {
        var result = await _vaccineService.GetPetVaccineScheduleAsync(
            petId,
            GetCurrentUserId(),
            IsAdminOrVet());

        return FromResult(result);
    }
}
