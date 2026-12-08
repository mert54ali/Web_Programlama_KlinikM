using System.ComponentModel.DataAnnotations;
using KlinikM.DTOs;

namespace KlinikM.ViewModels.Admin;

/// <summary>
/// Admin gelir ve hizmet bazlı randevu raporu ekranı için tarih filtreli görünüm modeli.
/// </summary>
public class ReportFilterViewModel
{
    [Display(Name = "Başlangıç Tarihi")]
    public DateOnly? StartDate { get; set; }

    [Display(Name = "Bitiş Tarihi")]
    public DateOnly? EndDate { get; set; }

    public List<ServiceRevenueReportDto> Rows { get; set; } = new();

    public int TotalAppointments => Rows.Sum(r => r.TotalAppointmentCount);
    public int TotalCompleted => Rows.Sum(r => r.CompletedAppointmentCount);
    public int TotalApproved => Rows.Sum(r => r.ApprovedAppointmentCount);
    public decimal GrandTotalRevenue => Rows.Sum(r => r.TotalRevenue);
}
