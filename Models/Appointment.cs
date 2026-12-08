using System.ComponentModel.DataAnnotations;

namespace KlinikM.Models;

/// <summary>
/// Bir üyenin evcil hayvanı için belirli bir veteriner hekim ve hizmet özelinde aldığı
/// randevuyu, işlem süresini, randevu anındaki ücreti, durumunu ve muayene notlarını tutar.
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    public int VeterinarianId { get; set; }

    public int ServiceId { get; set; }

    [Display(Name = "Randevu Tarih ve Saati")]
    public DateTime AppointmentDateTime { get; set; }

    [Range(5, 480)]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Range(0, 1000000)]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    [StringLength(1000)]
    [Display(Name = "Muayene Notları")]
    public string? ExaminationNotes { get; set; }

    /// <summary>
    /// Randevunun sisteme kaydedildiği tarih ve saat.
    /// </summary>
    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public Pet? Pet { get; set; }
    public ApplicationUser? Owner { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public Service? Service { get; set; }
}
