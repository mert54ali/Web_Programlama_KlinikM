using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Bir evcil hayvana uygulanan aşıları, uygulama tarihlerini ve yaklaşan tekrar (rapel)
/// tarihlerini takip eden aşı karnesi kaydıdır.
/// </summary>
public class VaccineRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Display(Name = "Uygulama Tarihi")]
    public DateOnly AdministeredDate { get; set; }

    [Display(Name = "Sonraki Hatırlatma Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    /// <summary>
    /// Aşının uygulandığı evcil hayvan kaydı.
    /// </summary>
    public Pet? Pet { get; set; }
}
