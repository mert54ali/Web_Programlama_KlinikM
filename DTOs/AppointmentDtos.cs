using System.ComponentModel.DataAnnotations;
using KlinikM.Models;

namespace KlinikM.DTOs;

/// <summary>
/// Randevu detaylarını ilişkili evcil hayvan, sahip, hekim ve hizmet özetleriyle taşıyan DTO.
/// </summary>
public class AppointmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianFullName { get; set; } = string.Empty;
    public string VeterinarianTitle { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public DateTime AppointmentDateTime { get; set; }
    public DateTime EndDateTime => AppointmentDateTime.AddMinutes(DurationMinutes);
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public AppointmentStatus Status { get; set; }
    public string StatusDisplay { get; set; } = string.Empty;
    public string? ExaminationNotes { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Yeni randevu oluşturma isteği için kullanılan giriş DTO'su.
/// </summary>
public class CreateAppointmentDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    [Display(Name = "Randevu Tarih ve Saati")]
    public DateTime AppointmentDateTime { get; set; }
}

/// <summary>
/// Belirli bir tarih ve hizmet için bir veteriner hekimin uygun başlangıç saatlerini taşır.
/// </summary>
public class AvailableSlotDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianFullName { get; set; } = string.Empty;
    public string VeterinarianTitle { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public List<TimeOnly> AvailableStartTimes { get; set; } = new();
    public List<string> FormattedStartTimes => AvailableStartTimes.Select(t => t.ToString("HH:mm")).ToList();
}
