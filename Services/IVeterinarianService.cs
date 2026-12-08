using KlinikM.DTOs;
using KlinikM.DTOs.Common;

namespace KlinikM.Services;

/// <summary>
/// Veteriner hekim profillerini, hizmet atamalarını ve haftalık çalışma saatlerini yöneten ortak servis sözleşmesi.
/// </summary>
public interface IVeterinarianService
{
    Task<ServiceResult<List<VeterinarianDto>>> GetAllVeterinariansAsync(bool onlyActive = false);
    Task<ServiceResult<List<VeterinarianDto>>> GetActiveVeterinariansAsync();
    Task<ServiceResult<List<VeterinarianDto>>> GetVeterinariansByServiceAsync(int serviceId);
    Task<ServiceResult<VeterinarianDto>> GetVeterinarianByIdAsync(int id);
    Task<ServiceResult<VeterinarianDto>> GetVeterinarianByUserIdAsync(string userId);

    Task<ServiceResult<VeterinarianDto>> CreateVeterinarianAsync(CreateUpdateVeterinarianDto dto);
    Task<ServiceResult<VeterinarianDto>> UpdateVeterinarianAsync(int id, CreateUpdateVeterinarianDto dto);
    Task<ServiceResult<bool>> DeleteVeterinarianAsync(int id);

    Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilitiesAsync(int veterinarianId);
    Task<ServiceResult<VeterinarianAvailabilityDto>> AddAvailabilityAsync(CreateAvailabilityDto dto);
    Task<ServiceResult<bool>> DeleteAvailabilityAsync(int availabilityId, int? veterinarianId = null);
}
