using System.ComponentModel.DataAnnotations;

namespace KlinikM.DTOs;

/// <summary>
/// Klinik hizmetlerini dış katmanlara (MVC, API, MCP) sunmak için kullanılan okuma DTO'su.
/// </summary>
public class ServiceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Yeni hizmet oluşturma veya mevcut hizmeti güncelleme işlemlerinde kullanılan giriş DTO'su.
/// </summary>
public class CreateUpdateServiceDto
{
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = string.Empty;

    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Range(0, 1000000, ErrorMessage = "Ücret 0 ile 1.000.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif Mi?")]
    public bool IsActive { get; set; } = true;
}
