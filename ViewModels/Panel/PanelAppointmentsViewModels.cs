using System.ComponentModel.DataAnnotations;
using KlinikM.DTOs;
using KlinikM.Models;

namespace KlinikM.ViewModels.Panel;

/// <summary>
/// Admin ve Veteriner ortak randevu yönetim sayfası için durum filtreli liste görünüm modeli.
/// </summary>
public class PanelAppointmentsViewModel
{
    public bool IsAdmin { get; set; }
    public AppointmentStatus? SelectedStatus { get; set; }
    public List<AppointmentDto> Appointments { get; set; } = new();

    public int TotalCount { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int CompletedCount { get; set; }
    public int RejectedCount { get; set; }
    public int CancelledCount { get; set; }
}

/// <summary>
/// Onaylı veya tamamlanmış bir randevuya muayene notu girme / güncelleme formu modeli.
/// </summary>
public class CompleteAppointmentViewModel
{
    [Required]
    public int Id { get; set; }

    [Required(ErrorMessage = "Muayene notu boş bırakılamaz.")]
    [StringLength(1000, MinimumLength = 3, ErrorMessage = "Muayene notu en az 3, en fazla 1000 karakter olmalıdır.")]
    [Display(Name = "Muayene Notları")]
    public string ExaminationNotes { get; set; } = string.Empty;

    public AppointmentStatus? ReturnStatus { get; set; }
}
