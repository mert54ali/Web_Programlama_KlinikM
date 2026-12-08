using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Sisteme kayıtlı bir üyenin (hayvan sahibinin) evcil hayvanına ait kimlik, tür, ırk,
/// doğum tarihi, ağırlık ve fotoğraf bilgilerini saklar.
/// </summary>
public class Pet
{
    public int Id { get; set; }

    /// <summary>
    /// Evcil hayvanın sahibi olan ApplicationUser kaydının yabancı anahtarı.
    /// </summary>
    [Required]
    public string OwnerId { get; set; } = string.Empty;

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
    /// wwwroot/uploads altında saklanan evcil hayvan fotoğrafının göreceli yolu (opsiyonel).
    /// </summary>
    [StringLength(260)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoPath { get; set; }

    /// <summary>
    /// Evcil hayvanın sahibi olan kullanıcı.
    /// </summary>
    public ApplicationUser? Owner { get; set; }

    /// <summary>
    /// Evcil hayvana uygulanmış ve planlanmış aşı kayıtları.
    /// </summary>
    public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();

    /// <summary>
    /// Evcil hayvan için alınmış tüm randevular.
    /// </summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
