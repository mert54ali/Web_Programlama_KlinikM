using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Bir randevunun oluşturulmasından sonuçlanmasına kadar geçebileceği
/// yaşam döngüsü durumlarını tanımlayan numaralandırma (enum) tipidir.
/// </summary>
public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    [Display(Name = "Reddedildi")]
    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3,

    [Display(Name = "İptal")]
    Iptal = 4
}
