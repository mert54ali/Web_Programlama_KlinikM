using System.ComponentModel.DataAnnotations;

namespace KlinikM.DTOs;

/// <summary>
/// Klinik kurumsal bilgilerini okumak ve güncellemek için kullanılan DTO sınıfı.
/// </summary>
public class ClinicInfoDto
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
