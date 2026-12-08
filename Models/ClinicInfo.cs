using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Veteriner kliniğinin temel kurumsal bilgilerini (ad, adres, telefon ve çalışma saatleri)
/// veritabanında tek bir yapılandırma kaydı olarak saklar.
/// </summary>
public class ClinicInfo
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres bilgisi zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon bilgisi zorunludur.")]
    [StringLength(30)]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Display(Name = "Açılış Saati")]
    public TimeOnly OpeningTime { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly ClosingTime { get; set; }
}
