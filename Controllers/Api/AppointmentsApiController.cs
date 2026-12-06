using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Api;

/// <summary>
/// Müsait randevu saatlerini sorgulama, rol bazlı randevu listeleme/detay görüntüleme ve
/// çakışma kontrollü yeni randevu oluşturma işlemlerini sağlayan REST API denetleyicisi.
/// </summary>
[Route("api/appointments")]
public class AppointmentsApiController : ApiControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    /// <summary>
    /// Belirtilen hizmet ve tarih için uygun veteriner hekimleri ve boş başlangıç saatlerini
    /// çakışma motoru üzerinden hesaplayıp döner.
    /// </summary>
    [HttpGet("available")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<AvailableSlotDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailable(
        [FromQuery] int? serviceId,
        [FromQuery] DateOnly? date)
    {
        if (!serviceId.HasValue || serviceId.Value <= 0)
        {
            return MapError("Geçerli bir 'serviceId' sorgu parametresi zorunludur.", ServiceErrorType.BadRequest);
        }

        if (!date.HasValue)
        {
            return MapError("Geçerli bir 'date' (yyyy-MM-dd) sorgu parametresi zorunludur.", ServiceErrorType.BadRequest);
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId.Value, date.Value);
        return FromResult(result);
    }

    /// <summary>
    /// Giriş yapan kullanıcının rolüne göre randevularını listeler
    /// (Admin tümünü, Veteriner kendisine atanmışları, Üye yalnızca kendi randevularını görür).
    /// </summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(List<AppointmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<AppointmentDto>>> GetMine()
    {
        var result = await _appointmentService.GetAppointmentsForUserAsync(GetCurrentUserId(), GetCurrentRole());
        return FromResult(result);
    }

    /// <summary>
    /// Belirtilen ID'ye sahip randevunun detayını döner (başkasına aitse 403, yoksa 404).
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var result = await _appointmentService.GetAppointmentByIdAsync(id, GetCurrentUserId(), GetCurrentRole());
        return FromResult(result);
    }

    /// <summary>
    /// Yeni randevu oluşturur (201 Created). Çakışma varsa 409 Conflict, kural hatasında 400 Bad Request,
    /// başka üyenin hayvanına erişimde 403 Forbidden döner.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Uye},{RoleNames.Admin}")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentDto dto)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var result = await _appointmentService.CreateAppointmentAsync(dto, GetCurrentUserId(), isAdmin);

        return FromCreatedResult(
            result,
            nameof(GetById),
            result.IsSuccess && result.Data is not null ? new { id = result.Data.Id } : null);
    }
}
