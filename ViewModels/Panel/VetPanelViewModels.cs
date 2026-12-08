using System.ComponentModel.DataAnnotations;
using KlinikM.DTOs;

namespace KlinikM.ViewModels.Panel;

/// <summary>
/// Veteriner Özet Panel (Dashboard) ekranı için hekime özel özet görünüm modeli.
/// </summary>
public class VetDashboardViewModel
{
    public VeterinarianDto? Veterinarian { get; set; }
    public int TotalAppointmentsCount { get; set; }
    public int PendingAppointmentsCount { get; set; }
    public int ApprovedAppointmentsCount { get; set; }
    public int CompletedAppointmentsCount { get; set; }
    public int AvailabilityCount { get; set; }
    public List<AppointmentDto> RecentAppointments { get; set; } = new();
}

/// <summary>
/// Haftalık çalışma/müsaitlik saat aralığı eklemek için ortak doğrulamalı form modeli
/// (hem Admin hem Veteriner ekranında ortak kullanılır).
/// </summary>
public class AvailabilityFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Haftanın günü seçilmelidir.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime >= EndTime)
        {
            yield return new ValidationResult(
                "Başlangıç saati bitiş saatinden küçük olmalıdır.",
                [nameof(EndTime)]);
        }
    }
}
