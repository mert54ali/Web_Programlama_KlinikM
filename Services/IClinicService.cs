using KlinikM.DTOs;
using KlinikM.DTOs.Common;

namespace KlinikM.Services;

/// <summary>
/// Klinik kurumsal bilgilerini ve sunulan veterinerlik hizmetlerini yöneten ortak servis sözleşmesi.
/// </summary>
public interface IClinicService
{
    Task<ServiceResult<ClinicInfoDto>> GetClinicInfoAsync();
    Task<ServiceResult<ClinicInfoDto>> UpdateClinicInfoAsync(ClinicInfoDto dto);

    Task<ServiceResult<List<ServiceDto>>> GetAllServicesAsync(bool onlyActive = false);
    Task<ServiceResult<ServiceDto>> GetServiceByIdAsync(int id);
    Task<ServiceResult<ServiceDto>> CreateServiceAsync(CreateUpdateServiceDto dto);
    Task<ServiceResult<ServiceDto>> UpdateServiceAsync(int id, CreateUpdateServiceDto dto);
    Task<ServiceResult<bool>> DeleteServiceAsync(int id);
}
