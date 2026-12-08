using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Models;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Services;

/// <summary>
/// LINQ GroupBy sorgularıyla hizmet türüne göre randevu adetlerini ve ciro raporunu üreten servis.
/// </summary>
public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<ServiceRevenueReportDto>>> GetServiceRevenueReportAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null)
    {
        if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
        {
            return ServiceResult<List<ServiceRevenueReportDto>>.BadRequest(
                "Başlangıç tarihi bitiş tarihinden büyük olamaz.");
        }

        var query = _context.Appointments
            .AsNoTracking()
            .AsQueryable();

        if (startDate.HasValue)
        {
            var startDateTime = startDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.AppointmentDateTime >= startDateTime);
        }

        if (endDate.HasValue)
        {
            var endExclusive = endDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.AppointmentDateTime < endExclusive);
        }

        // SQLite sağlayıcısı decimal sütunlarda SQL seviyesinde SUM desteklemediğinden,
        // yalnızca gerekli kolonlar hafif projeksiyonla çekilip LINQ GroupBy ile gruplanır.
        var rows = await query
            .Select(a => new
            {
                a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : "Bilinmeyen Hizmet",
                a.Status,
                a.Price
            })
            .ToListAsync();

        var report = rows
            .GroupBy(r => new { r.ServiceId, r.ServiceName })
            .Select(g => new ServiceRevenueReportDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                TotalAppointmentCount = g.Count(),
                CompletedAppointmentCount = g.Count(x => x.Status == AppointmentStatus.Tamamlandi),
                ApprovedAppointmentCount = g.Count(x => x.Status == AppointmentStatus.Onaylandi),
                TotalRevenue = g
                    .Where(x => x.Status == AppointmentStatus.Onaylandi || x.Status == AppointmentStatus.Tamamlandi)
                    .Sum(x => x.Price)
            })
            .OrderByDescending(r => r.TotalRevenue)
            .ThenBy(r => r.ServiceName)
            .ToList();

        return ServiceResult<List<ServiceRevenueReportDto>>.Success(report);
    }
}
