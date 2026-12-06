using KlinikM.DTOs;
using KlinikM.DTOs.Common;

namespace KlinikM.Services;

/// <summary>
/// Evcil hayvan aşı kayıtlarının CRUD işlemlerini, sahiplik tabanlı yetkilendirmeyi ve
/// geçmiş/yaklaşan aşı takvimi sorgularını yöneten ortak servis sözleşmesi.
/// </summary>
public interface IVaccineService
{
    Task<ServiceResult<List<VaccineRecordDto>>> GetVaccineRecordsByPetAsync(int petId, string currentUserId, bool isAdminOrVet);
    Task<ServiceResult<VaccineRecordDto>> GetVaccineRecordByIdAsync(int id, string currentUserId, bool isAdminOrVet);
    Task<ServiceResult<VaccineRecordDto>> CreateVaccineRecordAsync(CreateUpdateVaccineRecordDto dto, string currentUserId, bool isAdminOrVet);
    Task<ServiceResult<VaccineRecordDto>> UpdateVaccineRecordAsync(int id, CreateUpdateVaccineRecordDto dto, string currentUserId, bool isAdminOrVet);
    Task<ServiceResult<bool>> DeleteVaccineRecordAsync(int id, string currentUserId, bool isAdminOrVet);

    /// <summary>
    /// Belirli bir evcil hayvanın geçmiş ve yaklaşan (NextDueDate >= Bugün) aşılarını ayrı listeler halinde döner.
    /// </summary>
    Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleAsync(int petId, string currentUserId, bool isAdminOrVet);

    /// <summary>
    /// MCP araçlarının kullanması için yalnızca ilgili kullanıcının sahip olduğu hayvanı adına göre
    /// (büyük/küçük harf duyarsız) bulup geçmiş ve yaklaşan aşı takvimini döner.
    /// </summary>
    Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleByNameAsync(string petName, string ownerUserId);
}
