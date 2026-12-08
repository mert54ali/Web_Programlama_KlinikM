using System.ComponentModel.DataAnnotations;
using KlinikM.DTOs;

namespace KlinikM.ViewModels.Panel;

/// <summary>
/// Evcil hayvanlar ve aşı kayıtları yönetim ekranı için liste görünüm modeli.
/// </summary>
public class PanelVaccinesIndexViewModel
{
    public List<PetDto> Pets { get; set; } = new();
    public string? SearchTerm { get; set; }
}

/// <summary>
/// Aşı kaydı ekleme ve düzenleme ekranları için istemci/sunucu doğrulamalı form modeli.
/// </summary>
public class VaccineFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public int PetId { get; set; }

    public string PetName { get; set; } = string.Empty;
    public string OwnerFullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [Display(Name = "Uygulama Tarihi")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki Hatırlatma Tarihi (Opsiyonel)")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (NextDueDate.HasValue && NextDueDate.Value < AdministeredDate)
        {
            yield return new ValidationResult(
                "Sonraki hatırlatma tarihi uygulama tarihinden önce olamaz.",
                [nameof(NextDueDate)]);
        }
    }
}
