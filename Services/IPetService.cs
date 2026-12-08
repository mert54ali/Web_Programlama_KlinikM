using KlinikM.DTOs;
using KlinikM.DTOs.Common;

namespace KlinikM.Services;

/// <summary>
/// Evcil hayvan kayıtlarını IDOR yetkilendirme koruması ve güvenli fotoğraf yükleme
/// kurallarıyla yöneten ortak servis sözleşmesi.
/// </summary>
public interface IPetService
{
    Task<ServiceResult<List<PetDto>>> GetPetsAsync(string currentUserId, bool isAdminOrVet);
    Task<ServiceResult<PetDto>> GetPetByIdAsync(int id, string currentUserId, bool isAdminOrVet);
    Task<ServiceResult<PetDto>> CreatePetAsync(CreateUpdatePetDto dto, string currentUserId, bool isAdminOrVet, IFormFile? photoFile = null);
    Task<ServiceResult<PetDto>> UpdatePetAsync(int id, CreateUpdatePetDto dto, string currentUserId, bool isAdminOrVet, IFormFile? photoFile = null);
    Task<ServiceResult<bool>> DeletePetAsync(int id, string currentUserId, bool isAdminOrVet);

    /// <summary>
    /// Evcil hayvan fotoğrafını uzantı, boyut (maks. 5 MB) ve dosya başlığı (magic bytes) kontrollerinden
    /// geçirerek wwwroot/uploads/pets/ altına benzersiz GUID adıyla kaydeder.
    /// </summary>
    Task<ServiceResult<string>> SavePetPhotoAsync(IFormFile photoFile);

    /// <summary>
    /// wwwroot/uploads/pets/ altındaki eski fotoğraf dosyasını güvenli biçimde diskten temizler.
    /// </summary>
    void DeletePetPhoto(string? photoPath);
}
