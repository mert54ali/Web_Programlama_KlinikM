using KlinikM.DTOs;

namespace KlinikM.ViewModels.Admin;

/// <summary>
/// Admin Özet Panel (Dashboard) ekranındaki istatistik kartları ve son randevular için görünüm modeli.
/// </summary>
public class AdminDashboardViewModel
{
    public int TotalServicesCount { get; set; }
    public int ActiveServicesCount { get; set; }
    public int TotalVeterinariansCount { get; set; }
    public int ActiveVeterinariansCount { get; set; }
    public int TotalAppointmentsCount { get; set; }
    public int PendingAppointmentsCount { get; set; }
    public int TotalPetsCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public ClinicInfoDto? Clinic { get; set; }
    public List<AppointmentDto> RecentAppointments { get; set; } = new();
}
