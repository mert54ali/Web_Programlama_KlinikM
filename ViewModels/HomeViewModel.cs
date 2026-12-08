using KlinikM.Models;

namespace KlinikM.ViewModels;

/// <summary>
/// Ana sayfa (Home/Index) karşılama ekranında klinik bilgileri, aktif hizmetler
/// ve görev yapan veteriner hekimleri taşımak için kullanılan görünüm modeli.
/// </summary>
public class HomeViewModel
{
    public ClinicInfo? Clinic { get; set; }
    public List<Service> Services { get; set; } = new();
    public List<Veterinarian> Veterinarians { get; set; } = new();
}
