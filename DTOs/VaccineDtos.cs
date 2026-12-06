using System.ComponentModel.DataAnnotations;

namespace KlinikM.DTOs;

/// <summary>
/// Tek bir aşı kaydını dış katmanlara sunan DTO sınıfı.
/// </summary>
public class VaccineRecordDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string? Notes { get; set; }
    public bool IsUpcoming { get; set; }
    public bool IsOverdue { get; set; }
}

/// <summary>
/// Aşı kaydı oluşturma veya güncelleme işlemleri için giriş DTO'su.
/// </summary>
public class CreateUpdateVaccineRecordDto
{
    [Required]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Uygulama Tarihi")]
    public DateOnly AdministeredDate { get; set; }

    [Display(Name = "Sonraki Hatırlatma Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}

/// <summary>
/// Bir evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını ayrı listeler halinde taşıyan takvim DTO'su.
/// </summary>
public class PetVaccineScheduleDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerFullName { get; set; } = string.Empty;
    public List<VaccineRecordDto> PastVaccines { get; set; } = new();
    public List<VaccineRecordDto> UpcomingVaccines { get; set; } = new();
}
