using System.ComponentModel.DataAnnotations;

namespace KlinikM.ViewModels.Admin;

/// <summary>
/// Hizmet ekleme ve düzenleme ekranları için ortak form görünüm modeli.
/// </summary>
public class ServiceFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Süre alanı zorunludur.")]
    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; } = 30;

    [Required(ErrorMessage = "Ücret alanı zorunludur.")]
    [Range(0, 1000000, ErrorMessage = "Ücret 0 ile 1.000.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif Hizmet")]
    public bool IsActive { get; set; } = true;
}
