using System.ComponentModel.DataAnnotations;
using System.Globalization;
using KlinikM.DTOs;

namespace KlinikM.ViewModels.Member;

/// <summary>
/// Üyenin dinamik AJAX slot seçimiyle yeni randevu oluşturması için kullanılan görünüm modeli.
/// </summary>
public class AppointmentCreateViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Lütfen uygun bir veteriner hekim ve saat seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen uygun bir veteriner hekim seçiniz.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly SelectedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Lütfen uygun bir saat seçiniz.")]
    [Display(Name = "Randevu Saati")]
    public string SelectedTime { get; set; } = string.Empty;

    public List<PetDto> Pets { get; set; } = new();
    public List<ServiceDto> Services { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SelectedDate < DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Geçmiş bir tarih seçilemez.",
                [nameof(SelectedDate)]);
        }

        if (!string.IsNullOrWhiteSpace(SelectedTime) &&
            !TimeOnly.TryParseExact(SelectedTime.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            yield return new ValidationResult(
                "Geçerli bir randevu saati seçiniz.",
                [nameof(SelectedTime)]);
        }
    }
}
