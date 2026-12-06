using System.Security.Claims;
using KlinikM.Data;
using KlinikM.DTOs.Common;
using Microsoft.AspNetCore.Mvc;

namespace KlinikM.Controllers.Api;

/// <summary>
/// Tüm Klinik M REST API denetleyicileri için ortak temel sınıftır.
/// Servis katmanından dönen ServiceResult&lt;T&gt; nesnelerini standart HTTP durum kodlarına
/// (200, 201, 400, 401, 403, 404, 409) dönüştürür.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Standart okuma/güncelleme sonuçlarını 200 OK veya uygun HTTP hata koduna çevirir.
    /// </summary>
    protected ActionResult<T> FromResult<T>(ServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return Ok(result.Data);
        }

        return MapError(result.ErrorMessage, result.ErrorType);
    }

    /// <summary>
    /// Yeni kaynak oluşturma sonuçlarını 201 Created (Location başlığıyla) veya uygun hata koduna çevirir.
    /// </summary>
    protected ActionResult<T> FromCreatedResult<T>(
        ServiceResult<T> result,
        string actionName,
        object? routeValues)
    {
        if (result.IsSuccess)
        {
            return CreatedAtAction(actionName, routeValues, result.Data);
        }

        return MapError(result.ErrorMessage, result.ErrorType);
    }

    /// <summary>
    /// ServiceErrorType enum değerini karşılık gelen REST HTTP durum koduna eşler.
    /// </summary>
    protected ObjectResult MapError(string? message, ServiceErrorType errorType)
    {
        var statusCode = errorType switch
        {
            ServiceErrorType.BadRequest => StatusCodes.Status400BadRequest,
            ServiceErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ServiceErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
            ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(statusCode, new
        {
            status = statusCode,
            error = message ?? "İstek işlenirken bir hata oluştu."
        });
    }

    protected string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    protected string GetCurrentRole()
    {
        if (User.IsInRole(RoleNames.Admin)) return RoleNames.Admin;
        if (User.IsInRole(RoleNames.Veteriner)) return RoleNames.Veteriner;
        if (User.IsInRole(RoleNames.Uye)) return RoleNames.Uye;
        return string.Empty;
    }

    protected bool IsAdminOrVet() =>
        User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Veteriner);
}
