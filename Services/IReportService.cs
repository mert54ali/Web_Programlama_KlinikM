using KlinikM.DTOs;
using KlinikM.DTOs.Common;

namespace KlinikM.Services;

/// <summary>
/// Klinik hizmet bazlı randevu ve ciro istatistiklerini üreten raporlama servisi sözleşmesi.
/// </summary>
public interface IReportService
{
    /// <summary>
    /// İsteğe bağlı tarih aralığına göre her hizmetin toplam randevu sayısını, tamamlanan randevu
    /// sayısını ve Onaylandı + Tamamlandı randevular üzerinden toplam cirosunu döner.
    /// </summary>
    Task<ServiceResult<List<ServiceRevenueReportDto>>> GetServiceRevenueReportAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null);
}
