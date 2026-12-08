using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Klinikte görev yapan veteriner hekimlerin mesleki profil bilgilerini tutar.
/// Her veteriner hekim kaydı bir ApplicationUser hesabıyla bire-bir (1-1) ilişkilidir.
/// </summary>
public class Veterinarian
{
    public int Id { get; set; }

    /// <summary>
    /// Veteriner hekimin sisteme giriş yaptığı ApplicationUser kaydının yabancı anahtarı.
    /// </summary>
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [Display(Name = "Aktif Mi?")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Hekime ait kimlik (Identity) kullanıcı hesabı.
    /// </summary>
    public ApplicationUser? User { get; set; }

    /// <summary>
    /// Hekimin verebildiği hizmetleri tutan çoka-çok ilişki listesi.
    /// </summary>
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    /// <summary>
    /// Hekimin haftalık çalışma gün ve saat aralıkları.
    /// </summary>
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

    /// <summary>
    /// Hekime atanmış tüm randevular.
    /// </summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
