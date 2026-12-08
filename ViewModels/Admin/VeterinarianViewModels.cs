using System.ComponentModel.DataAnnotations;
using KlinikM.DTOs;
using KlinikM.ViewModels.Panel;

namespace KlinikM.ViewModels.Admin;

/// <summary>
/// Veteriner formlarında hekimin verebildiği hizmetleri çoklu checkbox listesi olarak göstermek için yardımcı model.
/// </summary>
public class ServiceCheckboxItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }
    public bool IsSelected { get; set; }
}

/// <summary>
/// Yeni veteriner hekim ve ilişkili ApplicationUser (Veteriner rolü) oluşturma formu görünüm modeli.
/// </summary>
public class VeterinarianCreateViewModel
{
    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Ad Soyad 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unvan alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Unvan 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [StringLength(300, ErrorMessage = "Uzmanlık alanları en fazla 300 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-posta Adresi")]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [RegularExpression(".*[a-z].*", ErrorMessage = "Şifre en az bir küçük harf içermelidir.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi (Boş bırakılırsa: sau)")]
    public string? Password { get; set; }

    [Display(Name = "Aktif Hekim")]
    public bool IsActive { get; set; } = true;

    public List<int> SelectedServiceIds { get; set; } = new();
    public List<ServiceCheckboxItem> AvailableServices { get; set; } = new();
}

/// <summary>
/// Mevcut veteriner hekim profili ve hizmet atamalarını düzenleme formu görünüm modeli.
/// </summary>
public class VeterinarianEditViewModel
{
    public int Id { get; set; }

    [Display(Name = "Hesap E-postası")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Ad Soyad 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unvan alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Unvan 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Unvan")]
    public string Title { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Uzmanlık alanları en fazla 300 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [Display(Name = "Aktif Hekim")]
    public bool IsActive { get; set; } = true;

    public List<int> SelectedServiceIds { get; set; } = new();
    public List<ServiceCheckboxItem> AvailableServices { get; set; } = new();
}

/// <summary>
/// Belirli bir veteriner hekimin haftalık müsaitlik saatlerini yönetme sayfası görünüm modeli.
/// </summary>
public class VeterinarianAvailabilitiesPageViewModel
{
    public VeterinarianDto Veterinarian { get; set; } = new();
    public List<VeterinarianAvailabilityDto> Availabilities { get; set; } = new();
    public AvailabilityFormViewModel NewAvailability { get; set; } = new();
}
