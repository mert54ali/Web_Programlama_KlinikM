using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Services;

/// <summary>
/// Veteriner hekim CRUD işlemleri, Identity kullanıcı bağlantısı, hizmet eşleştirmeleri
/// ve çakışma kontrollü haftalık müsaitlik yönetimini sağlar.
/// </summary>
public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<ServiceResult<List<VeterinarianDto>>> GetAllVeterinariansAsync(bool onlyActive = false)
    {
        var query = BuildVeterinarianQuery();

        if (onlyActive)
        {
            query = query.Where(v => v.IsActive);
        }

        var vets = await query
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return ServiceResult<List<VeterinarianDto>>.Success(vets.Select(MapToVeterinarianDto).ToList());
    }

    public Task<ServiceResult<List<VeterinarianDto>>> GetActiveVeterinariansAsync() =>
        GetAllVeterinariansAsync(onlyActive: true);

    public async Task<ServiceResult<List<VeterinarianDto>>> GetVeterinariansByServiceAsync(int serviceId)
    {
        var serviceExists = await _context.Services.AnyAsync(s => s.Id == serviceId);
        if (!serviceExists)
        {
            return ServiceResult<List<VeterinarianDto>>.NotFound("Seçilen hizmet bulunamadı.");
        }

        // LINQ filtresi: Yalnızca aktif olan ve belirtilen hizmeti verebilen hekimler getirilir.
        var vets = await BuildVeterinarianQuery()
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return ServiceResult<List<VeterinarianDto>>.Success(vets.Select(MapToVeterinarianDto).ToList());
    }

    public async Task<ServiceResult<VeterinarianDto>> GetVeterinarianByIdAsync(int id)
    {
        var vet = await BuildVeterinarianQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return ServiceResult<VeterinarianDto>.NotFound("Veteriner hekim kaydı bulunamadı.");
        }

        return ServiceResult<VeterinarianDto>.Success(MapToVeterinarianDto(vet));
    }

    public async Task<ServiceResult<VeterinarianDto>> GetVeterinarianByUserIdAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return ServiceResult<VeterinarianDto>.BadRequest("Kullanıcı kimliği belirtilmelidir.");
        }

        var vet = await BuildVeterinarianQuery()
            .FirstOrDefaultAsync(v => v.UserId == userId);

        if (vet is null)
        {
            return ServiceResult<VeterinarianDto>.NotFound("Bu kullanıcı hesabına bağlı bir veteriner profili bulunamadı.");
        }

        return ServiceResult<VeterinarianDto>.Success(MapToVeterinarianDto(vet));
    }

    public async Task<ServiceResult<VeterinarianDto>> CreateVeterinarianAsync(CreateUpdateVeterinarianDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Title))
        {
            return ServiceResult<VeterinarianDto>.BadRequest("Ad Soyad ve Unvan alanları zorunludur.");
        }

        // Seçilen hizmet ID'lerinin veritabanında mevcut olduğunu kullanıcı oluşturmadan önce doğrula.
        var distinctServiceIds = (dto.ServiceIds ?? new List<int>()).Distinct().ToList();
        if (distinctServiceIds.Count > 0)
        {
            var validCount = await _context.Services.CountAsync(s => distinctServiceIds.Contains(s.Id));
            if (validCount != distinctServiceIds.Count)
            {
                return ServiceResult<VeterinarianDto>.BadRequest("Seçilen hizmetlerden biri veya birkaçı veritabanında bulunamadı.");
            }
        }

        ApplicationUser user;

        // İş kuralı: Mevcut kullanıcı bağlanabilir veya yeni Veteriner Identity hesabı oluşturulabilir.
        if (!string.IsNullOrWhiteSpace(dto.ExistingUserId))
        {
            var existingUser = await _userManager.FindByIdAsync(dto.ExistingUserId.Trim());
            if (existingUser is null)
            {
                return ServiceResult<VeterinarianDto>.NotFound("Bağlanmak istenen kullanıcı hesabı bulunamadı.");
            }

            var alreadyLinked = await _context.Veterinarians.AnyAsync(v => v.UserId == existingUser.Id);
            if (alreadyLinked)
            {
                return ServiceResult<VeterinarianDto>.Conflict("Bu kullanıcı hesabı zaten başka bir veteriner profiline bağlı.");
            }

            if (!await _userManager.IsInRoleAsync(existingUser, RoleNames.Veteriner))
            {
                var roleResult = await _userManager.AddToRoleAsync(existingUser, RoleNames.Veteriner);
                if (!roleResult.Succeeded)
                {
                    return ServiceResult<VeterinarianDto>.BadRequest(FormatIdentityErrors(roleResult));
                }
            }

            user = existingUser;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return ServiceResult<VeterinarianDto>.BadRequest(
                    "Yeni veteriner hekim hesabı oluşturmak için E-posta ve Şifre girilmeli veya mevcut bir kullanıcı seçilmelidir.");
            }

            var email = dto.Email.Trim();
            var existingByEmail = await _userManager.FindByEmailAsync(email);
            if (existingByEmail is not null)
            {
                return ServiceResult<VeterinarianDto>.Conflict(
                    "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut. Mevcut kullanıcıyı bağlamak için ExistingUserId kullanabilirsiniz.");
            }

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = dto.FullName.Trim(),
                EmailConfirmed = true,
                McpApiKey = ApplicationUser.GenerateMcpApiKey()
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
            {
                return ServiceResult<VeterinarianDto>.BadRequest(FormatIdentityErrors(createResult));
            }

            var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Veteriner);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return ServiceResult<VeterinarianDto>.BadRequest(FormatIdentityErrors(roleResult));
            }
        }

        var vet = new Veterinarian
        {
            UserId = user.Id,
            FullName = dto.FullName.Trim(),
            Title = dto.Title.Trim(),
            Specialties = dto.Specialties?.Trim() ?? string.Empty,
            IsActive = dto.IsActive,
            VeterinarianServices = distinctServiceIds
                .Select(serviceId => new Models.VeterinarianService { ServiceId = serviceId })
                .ToList()
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        return await GetVeterinarianByIdAsync(vet.Id);
    }

    public async Task<ServiceResult<VeterinarianDto>> UpdateVeterinarianAsync(int id, CreateUpdateVeterinarianDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Title))
        {
            return ServiceResult<VeterinarianDto>.BadRequest("Ad Soyad ve Unvan alanları zorunludur.");
        }

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return ServiceResult<VeterinarianDto>.NotFound("Güncellenecek veteriner hekim bulunamadı.");
        }

        var distinctServiceIds = (dto.ServiceIds ?? new List<int>()).Distinct().ToList();
        if (distinctServiceIds.Count > 0)
        {
            var validCount = await _context.Services.CountAsync(s => distinctServiceIds.Contains(s.Id));
            if (validCount != distinctServiceIds.Count)
            {
                return ServiceResult<VeterinarianDto>.BadRequest("Seçilen hizmetlerden biri veya birkaçı veritabanında bulunamadı.");
            }
        }

        vet.FullName = dto.FullName.Trim();
        vet.Title = dto.Title.Trim();
        vet.Specialties = dto.Specialties?.Trim() ?? string.Empty;
        vet.IsActive = dto.IsActive;

        // İlişkili kullanıcı hesabının Ad Soyad bilgisini senkronize tut.
        if (vet.User is not null)
        {
            vet.User.FullName = vet.FullName;
        }

        // Ara tablo (VeterinarianService) senkronizasyonu: kaldırılanları sil, yenileri ekle.
        var toRemove = vet.VeterinarianServices
            .Where(vs => !distinctServiceIds.Contains(vs.ServiceId))
            .ToList();

        foreach (var item in toRemove)
        {
            vet.VeterinarianServices.Remove(item);
        }

        var currentServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToHashSet();
        foreach (var serviceId in distinctServiceIds.Where(sid => !currentServiceIds.Contains(sid)))
        {
            vet.VeterinarianServices.Add(new Models.VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();

        return await GetVeterinarianByIdAsync(vet.Id);
    }

    public async Task<ServiceResult<bool>> DeleteVeterinarianAsync(int id)
    {
        var vet = await _context.Veterinarians.FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return ServiceResult<bool>.NotFound("Silinecek veteriner hekim bulunamadı.");
        }

        // İş kuralı: Randevu kaydı bulunan hekim veri bütünlüğü için silinemez, pasif yapılabilir.
        var hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        if (hasAppointments)
        {
            return ServiceResult<bool>.Conflict(
                "Bu veteriner hekime bağlı randevu kayıtları bulunduğu için silinemez. Hekimi pasif duruma getirebilirsiniz.");
        }

        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilitiesAsync(int veterinarianId)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null)
        {
            return ServiceResult<List<VeterinarianAvailabilityDto>>.NotFound("Veteriner hekim bulunamadı.");
        }

        var items = await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        var orderedDtos = items
            .OrderBy(a => TurkishDisplayHelper.GetMondayFirstSortOrder(a.DayOfWeek))
            .ThenBy(a => a.StartTime)
            .Select(a => MapToAvailabilityDto(a, vet.FullName))
            .ToList();

        return ServiceResult<List<VeterinarianAvailabilityDto>>.Success(orderedDtos);
    }

    public async Task<ServiceResult<VeterinarianAvailabilityDto>> AddAvailabilityAsync(CreateAvailabilityDto dto)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId);

        if (vet is null)
        {
            return ServiceResult<VeterinarianAvailabilityDto>.NotFound("Veteriner hekim bulunamadı.");
        }

        // İş kuralı 1: Başlangıç saati bitiş saatinden küçük olmalıdır.
        if (dto.StartTime >= dto.EndTime)
        {
            return ServiceResult<VeterinarianAvailabilityDto>.BadRequest(
                "Başlangıç saati bitiş saatinden küçük olmalıdır.");
        }

        // İş kuralı 2: Aynı gün içindeki mevcut müsaitlik saat aralıklarıyla çakışmaya izin verilmez.
        var sameDayAvailabilities = await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == dto.VeterinarianId && a.DayOfWeek == dto.DayOfWeek)
            .ToListAsync();

        var overlapping = sameDayAvailabilities.FirstOrDefault(existing =>
            dto.StartTime < existing.EndTime && existing.StartTime < dto.EndTime);

        if (overlapping is not null)
        {
            return ServiceResult<VeterinarianAvailabilityDto>.Conflict(
                $"{TurkishDisplayHelper.GetDayName(dto.DayOfWeek)} günü için girilen {dto.StartTime:HH:mm} - {dto.EndTime:HH:mm} aralığı, " +
                $"mevcut {overlapping.StartTime:HH:mm} - {overlapping.EndTime:HH:mm} çalışma aralığı ile çakışmaktadır.");
        }

        var availability = new VeterinarianAvailability
        {
            VeterinarianId = dto.VeterinarianId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime
        };

        _context.VeterinarianAvailabilities.Add(availability);
        await _context.SaveChangesAsync();

        return ServiceResult<VeterinarianAvailabilityDto>.Success(MapToAvailabilityDto(availability, vet.FullName));
    }

    public async Task<ServiceResult<bool>> DeleteAvailabilityAsync(int availabilityId, int? veterinarianId = null)
    {
        var availability = await _context.VeterinarianAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId);

        if (availability is null)
        {
            return ServiceResult<bool>.NotFound("Silinecek müsaitlik kaydı bulunamadı.");
        }

        // Güvenlik kontrolü: Hekim yalnızca kendi müsaitlik kaydını silebilir.
        if (veterinarianId.HasValue && availability.VeterinarianId != veterinarianId.Value)
        {
            return ServiceResult<bool>.Forbidden("Başka bir veteriner hekime ait müsaitlik kaydını silemezsiniz.");
        }

        _context.VeterinarianAvailabilities.Remove(availability);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Success(true);
    }

    private IQueryable<Veterinarian> BuildVeterinarianQuery() =>
        _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities);

    private static VeterinarianDto MapToVeterinarianDto(Veterinarian vet) => new()
    {
        Id = vet.Id,
        UserId = vet.UserId,
        Email = vet.User?.Email ?? string.Empty,
        FullName = vet.FullName,
        Title = vet.Title,
        Specialties = vet.Specialties,
        IsActive = vet.IsActive,
        ServiceIds = vet.VeterinarianServices
            .Select(vs => vs.ServiceId)
            .OrderBy(id => id)
            .ToList(),
        Services = vet.VeterinarianServices
            .Where(vs => vs.Service is not null)
            .OrderBy(vs => vs.Service!.Name)
            .Select(vs => new ServiceDto
            {
                Id = vs.Service!.Id,
                Name = vs.Service.Name,
                Description = vs.Service.Description,
                DurationMinutes = vs.Service.DurationMinutes,
                Price = vs.Service.Price,
                IsActive = vs.Service.IsActive
            })
            .ToList(),
        Availabilities = vet.Availabilities
            .OrderBy(a => TurkishDisplayHelper.GetMondayFirstSortOrder(a.DayOfWeek))
            .ThenBy(a => a.StartTime)
            .Select(a => MapToAvailabilityDto(a, vet.FullName))
            .ToList()
    };

    private static VeterinarianAvailabilityDto MapToAvailabilityDto(VeterinarianAvailability a, string vetFullName) => new()
    {
        Id = a.Id,
        VeterinarianId = a.VeterinarianId,
        VeterinarianFullName = vetFullName,
        DayOfWeek = a.DayOfWeek,
        DayNameTr = TurkishDisplayHelper.GetDayName(a.DayOfWeek),
        StartTime = a.StartTime,
        EndTime = a.EndTime
    };

    private static string FormatIdentityErrors(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Code switch
        {
            "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi zaten kullanılıyor.",
            "PasswordTooShort" => "Şifre en az 3 karakter uzunluğunda olmalıdır.",
            "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
            _ => e.Description
        }));
}
