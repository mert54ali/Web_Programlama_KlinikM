using System.ComponentModel.DataAnnotations;

namespace KlinikM.ViewModels.Admin;

/// <summary>
/// Klinik kurumsal bilgilerini düzenleme formu için istemci ve sunucu doğrulamalı görünüm modeli.
/// </summary>
public class ClinicEditViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Klinik adı 2 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres bilgisi zorunludur.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Adres en az 5, en fazla 300 karakter olmalıdır.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon bilgisi zorunludur.")]
    [StringLength(30, MinimumLength = 7, ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OpeningTime >= ClosingTime)
        {
            yield return new ValidationResult(
                "Açılış saati kapanış saatinden önce olmalıdır.",
                [nameof(ClosingTime)]);
        }
    }
}
