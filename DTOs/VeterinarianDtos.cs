using System.ComponentModel.DataAnnotations;

namespace KlinikM.DTOs;

/// <summary>
/// Veteriner hekim bilgilerini, verebildiği hizmetleri ve çalışma saatlerini dış katmanlara taşıyan DTO.
/// </summary>
public class VeterinarianDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Specialties { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<int> ServiceIds { get; set; } = new();
    public List<ServiceDto> Services { get; set; } = new();
    public List<VeterinarianAvailabilityDto> Availabilities { get; set; } = new();
}

/// <summary>
/// Veteriner hekim oluşturma veya güncelleme verilerini taşır.
/// Oluşturma sırasında mevcut bir kullanıcı (ExistingUserId) bağlanabilir veya
/// E-posta + Şifre ile yeni bir Veteriner kullanıcı hesabı açılabilir.
/// </summary>
public class CreateUpdateVeterinarianDto
{
    /// <summary>
    /// Mevcut bir ApplicationUser hesabını veteriner profiline bağlamak için kullanılır (opsiyonel).
    /// </summary>
    [Display(Name = "Mevcut Kullanıcı")]
    public string? ExistingUserId { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta Adresi")]
    public string? Email { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unvan alanı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [Display(Name = "Aktif Mi?")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Hekimin verebildiği hizmet ID'lerinin listesi (VeterinarianService ara tablosu).
    /// </summary>
    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> ServiceIds { get; set; } = new();
}

/// <summary>
/// Veteriner hekimin haftalık çalışma gün ve saat aralığını temsil eden DTO.
/// </summary>
public class VeterinarianAvailabilityDto
{
    public int Id { get; set; }
    public int VeterinarianId { get; set; }
    public string VeterinarianFullName { get; set; } = string.Empty;
    public DayOfWeek DayOfWeek { get; set; }
    public string DayNameTr { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

/// <summary>
/// Veteriner hekime yeni çalışma/müsaitlik saat aralığı eklemek için kullanılan DTO.
/// </summary>
public class CreateAvailabilityDto
{
    [Required]
    public int VeterinarianId { get; set; }

    [Required]
    [Display(Name = "Haftanın Günü")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [Required]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }
}
