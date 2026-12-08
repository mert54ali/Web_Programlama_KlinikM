using KlinikM.DTOs;
using KlinikM.DTOs.Common;

namespace KlinikM.Services;

/// <summary>
/// Uygun randevu saatlerinin hesaplanması, çakışma kontrollü randevu oluşturma,
/// rol bazlı görüntüleme ve randevu durum geçişlerini (onay, red, tamamlama, iptal) yöneten servis sözleşmesi.
/// </summary>
public interface IAppointmentService
{
    Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date);
    Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentDto dto, string currentUserId, bool isAdmin);

    Task<ServiceResult<List<AppointmentDto>>> GetAppointmentsForUserAsync(string currentUserId, string role);
    Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(int id, string currentUserId, string role);

    Task<ServiceResult<AppointmentDto>> ApproveAppointmentAsync(int id, string currentUserId, string role);
    Task<ServiceResult<AppointmentDto>> RejectAppointmentAsync(int id, string currentUserId, string role);
    Task<ServiceResult<AppointmentDto>> CompleteAppointmentAsync(int id, string examinationNotes, string currentUserId, string role);
    Task<ServiceResult<AppointmentDto>> CancelAppointmentAsync(int id, string currentUserId, string role);

    Task<ServiceResult<bool>> DeleteAppointmentAsync(int id);
}
