using System.ComponentModel.DataAnnotations;

namespace KlinikM.DTOs;

/// <summary>
/// Evcil hayvan bilgilerini sahip özet bilgisiyle birlikte dış katmanlara taşıyan DTO.
/// </summary>
public class PetDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public double WeightKg { get; set; }
    public string? PhotoPath { get; set; }
}

/// <summary>
/// Yeni evcil hayvan ekleme veya mevcut kaydı güncelleme işlemlerinde kullanılan DTO.
/// </summary>
public class CreateUpdatePetDto
{
    /// <summary>
    /// Yalnızca Admin veya Veteriner bir üye adına evcil hayvan oluştururken doldurabilir.
    /// Üye rolündeki kullanıcılarda oturum sahibi kullanıcı otomatik atanır.
    /// </summary>
    public string? OwnerId { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; }

    [Range(0.1, 200, ErrorMessage = "Ağırlık 0.1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public double WeightKg { get; set; }

    /// <summary>
    /// Güncelleme sırasında mevcut fotoğrafın kaldırılması istenirse true olarak gönderilir.
    /// </summary>
    public bool RemovePhoto { get; set; }
}
