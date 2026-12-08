using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Models;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Services;

/// <summary>
/// Klinik bilgisi okuma/güncelleme ve hizmet kataloğu (CRUD) iş kurallarını yürüten servis.
/// </summary>
public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _context;

    public ClinicService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<ClinicInfoDto>> GetClinicInfoAsync()
    {
        var clinic = await _context.ClinicInfos
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic is null)
        {
            return ServiceResult<ClinicInfoDto>.NotFound("Klinik bilgisi kaydı bulunamadı.");
        }

        return ServiceResult<ClinicInfoDto>.Success(MapToClinicInfoDto(clinic));
    }

    public async Task<ServiceResult<ClinicInfoDto>> UpdateClinicInfoAsync(ClinicInfoDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) ||
            string.IsNullOrWhiteSpace(dto.Address) ||
            string.IsNullOrWhiteSpace(dto.Phone))
        {
            return ServiceResult<ClinicInfoDto>.BadRequest("Klinik adı, adres ve telefon bilgileri zorunludur.");
        }

        // İş kuralı: Açılış saati kapanış saatinden önce olmalıdır.
        if (dto.OpeningTime >= dto.ClosingTime)
        {
            return ServiceResult<ClinicInfoDto>.BadRequest("Açılış saati kapanış saatinden önce olmalıdır.");
        }

        var clinic = await _context.ClinicInfos
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (clinic is null)
        {
            clinic = new ClinicInfo();
            _context.ClinicInfos.Add(clinic);
        }

        clinic.Name = dto.Name.Trim();
        clinic.Address = dto.Address.Trim();
        clinic.Phone = dto.Phone.Trim();
        clinic.OpeningTime = dto.OpeningTime;
        clinic.ClosingTime = dto.ClosingTime;

        await _context.SaveChangesAsync();

        return ServiceResult<ClinicInfoDto>.Success(MapToClinicInfoDto(clinic));
    }

    public async Task<ServiceResult<List<ServiceDto>>> GetAllServicesAsync(bool onlyActive = false)
    {
        var query = _context.Services.AsNoTracking();

        if (onlyActive)
        {
            query = query.Where(s => s.IsActive);
        }

        var services = await query
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .ToListAsync();

        return ServiceResult<List<ServiceDto>>.Success(services);
    }

    public async Task<ServiceResult<ServiceDto>> GetServiceByIdAsync(int id)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
        {
            return ServiceResult<ServiceDto>.NotFound("İstenen hizmet bulunamadı.");
        }

        return ServiceResult<ServiceDto>.Success(MapToServiceDto(service));
    }

    public async Task<ServiceResult<ServiceDto>> CreateServiceAsync(CreateUpdateServiceDto dto)
    {
        var validationError = ValidateServiceDto(dto);
        if (validationError is not null)
        {
            return ServiceResult<ServiceDto>.BadRequest(validationError);
        }

        var normalizedName = dto.Name.Trim();

        // İş kuralı: Aynı isimde mükerrer hizmet kaydı oluşturulmasını engelle (Türkçe büyük/küçük harf duyarsız).
        var existingNames = await _context.Services
            .AsNoTracking()
            .Select(s => s.Name)
            .ToListAsync();

        if (existingNames.Any(n => string.Equals(n.Trim(), normalizedName, StringComparison.OrdinalIgnoreCase) ||
                                   TurkishDisplayHelper.TurkishCulture.CompareInfo.Compare(
                                       n.Trim(), normalizedName, System.Globalization.CompareOptions.IgnoreCase) == 0))
        {
            return ServiceResult<ServiceDto>.Conflict($"'{normalizedName}' adında bir hizmet zaten mevcut.");
        }

        var service = new Service
        {
            Name = normalizedName,
            Description = dto.Description?.Trim() ?? string.Empty,
            DurationMinutes = dto.DurationMinutes,
            Price = dto.Price,
            IsActive = dto.IsActive
        };

        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        return ServiceResult<ServiceDto>.Success(MapToServiceDto(service));
    }

    public async Task<ServiceResult<ServiceDto>> UpdateServiceAsync(int id, CreateUpdateServiceDto dto)
    {
        var validationError = ValidateServiceDto(dto);
        if (validationError is not null)
        {
            return ServiceResult<ServiceDto>.BadRequest(validationError);
        }

        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return ServiceResult<ServiceDto>.NotFound("Güncellenecek hizmet bulunamadı.");
        }

        var normalizedName = dto.Name.Trim();

        var otherNames = await _context.Services
            .AsNoTracking()
            .Where(s => s.Id != id)
            .Select(s => s.Name)
            .ToListAsync();

        if (otherNames.Any(n => string.Equals(n.Trim(), normalizedName, StringComparison.OrdinalIgnoreCase) ||
                                TurkishDisplayHelper.TurkishCulture.CompareInfo.Compare(
                                    n.Trim(), normalizedName, System.Globalization.CompareOptions.IgnoreCase) == 0))
        {
            return ServiceResult<ServiceDto>.Conflict($"'{normalizedName}' adında başka bir hizmet zaten mevcut.");
        }

        service.Name = normalizedName;
        service.Description = dto.Description?.Trim() ?? string.Empty;
        service.DurationMinutes = dto.DurationMinutes;
        service.Price = dto.Price;
        service.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();

        return ServiceResult<ServiceDto>.Success(MapToServiceDto(service));
    }

    public async Task<ServiceResult<bool>> DeleteServiceAsync(int id)
    {
        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service is null)
        {
            return ServiceResult<bool>.NotFound("Silinecek hizmet bulunamadı.");
        }

        // İş kuralı: Randevu geçmişi bulunan bir hizmet veri bütünlüğü gereği fiziksel olarak silinemez.
        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            return ServiceResult<bool>.Conflict(
                "Bu hizmete bağlı randevu kayıtları bulunduğu için silinemez. Bunun yerine hizmeti pasif duruma getirebilirsiniz.");
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Success(true);
    }

    private static string? ValidateServiceDto(CreateUpdateServiceDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return "Hizmet adı zorunludur.";

        if (dto.DurationMinutes < 5 || dto.DurationMinutes > 480)
            return "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.";

        if (dto.Price < 0 || dto.Price > 1_000_000m)
            return "Hizmet ücreti geçerli bir aralıkta olmalıdır.";

        return null;
    }

    private static ClinicInfoDto MapToClinicInfoDto(ClinicInfo clinic) => new()
    {
        Id = clinic.Id,
        Name = clinic.Name,
        Address = clinic.Address,
        Phone = clinic.Phone,
        OpeningTime = clinic.OpeningTime,
        ClosingTime = clinic.ClosingTime
    };

    private static ServiceDto MapToServiceDto(Service service) => new()
    {
        Id = service.Id,
        Name = service.Name,
        Description = service.Description,
        DurationMinutes = service.DurationMinutes,
        Price = service.Price,
        IsActive = service.IsActive
    };
}
