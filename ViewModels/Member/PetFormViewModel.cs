using System.ComponentModel.DataAnnotations;

namespace KlinikM.ViewModels.Member;

/// <summary>
/// Üyenin evcil hayvan ekleme ve düzenleme ekranları için istemci/sunucu doğrulamalı form modeli.
/// </summary>
public class PetFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 1, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    [Display(Name = "Evcil Hayvan Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Ağırlık alanı zorunludur.")]
    [Range(0.1, 200, ErrorMessage = "Ağırlık 0.1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public double WeightKg { get; set; } = 3.5;

    /// <summary>
    /// Düzenleme ekranında mevcut fotoğraf önizlemesi için kullanılır.
    /// </summary>
    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Fotoğraf (Opsiyonel · JPG, PNG, WEBP · Maks. 5 MB)")]
    public IFormFile? PhotoFile { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Doğum tarihi bugünden ileri bir tarih olamaz.",
                [nameof(BirthDate)]);
        }
    }
}
