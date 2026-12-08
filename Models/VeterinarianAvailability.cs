using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Bir veteriner hekimin haftanın belirli bir günündeki çalışma ve randevu kabul
/// saat aralığını (başlangıç - bitiş) tanımlar.
/// </summary>
public class VeterinarianAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }

    [Display(Name = "Haftanın Günü")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    /// <summary>
    /// Müsaitlik kaydının ait olduğu veteriner hekim.
    /// </summary>
    public Veterinarian? Veterinarian { get; set; }
}
