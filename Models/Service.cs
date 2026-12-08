using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Klinik M tarafından sunulan veterinerlik hizmetlerini (muayene, aşı, diş temizliği, bakım vb.),
/// standart işlem sürelerini ve güncel ücret bilgilerini temsil eder.
/// </summary>
public class Service
{
    public int Id { get; set; }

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

    [Range(0, 1000000, ErrorMessage = "Ücret geçerli bir tutar olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif Mi?")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Bu hizmeti verebilen veteriner hekimlerle olan çoka-çok bağlantı kayıtları.
    /// </summary>
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    /// <summary>
    /// Bu hizmet için alınmış tüm randevular.
    /// </summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
