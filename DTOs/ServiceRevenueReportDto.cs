namespace KlinikM.DTOs;

/// <summary>
/// Hizmet türüne göre randevu adetlerini ve toplam ciroyu taşıyan rapor DTO'su.
/// </summary>
public class ServiceRevenueReportDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int TotalAppointmentCount { get; set; }
    public int CompletedAppointmentCount { get; set; }
    public int ApprovedAppointmentCount { get; set; }
    public decimal TotalRevenue { get; set; }
}
