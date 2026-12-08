using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Models;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Services;

/// <summary>
/// Randevu iş kurallarını (müsait slot üretimi, dakika bazlı çakışma denetimi,
/// sahiplik/rol yetkilendirmesi ve durum makinesi geçişleri) merkezi olarak uygulayan servis.
/// </summary>
public class AppointmentService : IAppointmentService
{
    private const int SlotStepMinutes = 30;

    /// <summary>
    /// Zaman aralığını meşgul eden aktif randevu durumları (Reddedildi ve Iptal saatleri serbest bırakır).
    /// </summary>
    private static readonly AppointmentStatus[] BlockingStatuses =
    [
        AppointmentStatus.Bekliyor,
        AppointmentStatus.Onaylandi,
        AppointmentStatus.Tamamlandi
    ];

    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<AvailableSlotDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date < today)
        {
            return ServiceResult<List<AvailableSlotDto>>.BadRequest(
                "Geçmiş tarihler için uygun randevu saatleri sorgulanamaz.");
        }

        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service is null)
        {
            return ServiceResult<List<AvailableSlotDto>>.NotFound("Seçilen hizmet bulunamadı.");
        }

        if (!service.IsActive)
        {
            return ServiceResult<List<AvailableSlotDto>>.BadRequest("Seçilen hizmet şu anda aktif değildir.");
        }

        var targetDayOfWeek = date.DayOfWeek;

        // 1. Seçilen hizmeti verebilen aktif hekimleri ve o güne ait çalışma aralıklarını getir.
        var eligibleVets = await _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .Include(v => v.Availabilities.Where(a => a.DayOfWeek == targetDayOfWeek))
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var vetIds = eligibleVets
            .Where(v => v.Availabilities.Count > 0)
            .Select(v => v.Id)
            .ToList();

        if (vetIds.Count == 0)
        {
            return ServiceResult<List<AvailableSlotDto>>.Success(new List<AvailableSlotDto>());
        }

        // 2. O günkü aktif randevuları (Bekliyor, Onaylandi, Tamamlandi) tek sorguda çek.
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var existingAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId) &&
                        a.AppointmentDateTime >= dayStart &&
                        a.AppointmentDateTime < dayEnd &&
                        BlockingStatuses.Contains(a.Status))
            .Select(a => new
            {
                a.VeterinarianId,
                Start = a.AppointmentDateTime,
                End = a.AppointmentDateTime.AddMinutes(a.DurationMinutes)
            })
            .ToListAsync();

        var appointmentsByVet = existingAppointments
            .GroupBy(a => a.VeterinarianId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var now = DateTime.Now;
        var isToday = date == today;
        var results = new List<AvailableSlotDto>();

        // 3. Her hekim için 30 dakikalık adımlarla slot üret, hizmet süresi ve çakışma kontrollerini uygula.
        foreach (var vet in eligibleVets.Where(v => v.Availabilities.Count > 0))
        {
            appointmentsByVet.TryGetValue(vet.Id, out var vetAppointments);
            var availableTimes = new List<TimeOnly>();

            foreach (var availability in vet.Availabilities.OrderBy(a => a.StartTime))
            {
                var rangeStart = date.ToDateTime(availability.StartTime);
                var rangeEnd = date.ToDateTime(availability.EndTime);

                // Slot başlangıcı + hizmet süresi hekimin bitiş saatini (EndTime) aşmamalıdır.
                for (var slotStart = rangeStart;
                     slotStart.AddMinutes(service.DurationMinutes) <= rangeEnd;
                     slotStart = slotStart.AddMinutes(SlotStepMinutes))
                {
                    // Seçilen tarih bugünse şu anki saatten geçmiş slotları ele.
                    if (isToday && slotStart <= now)
                    {
                        continue;
                    }

                    var slotEnd = slotStart.AddMinutes(service.DurationMinutes);

                    // Tam dakika bazlı çakışma kuralı: slotStart < existingEnd && existingStart < slotEnd
                    var hasConflict = vetAppointments is not null &&
                                      vetAppointments.Any(existing =>
                                          slotStart < existing.End && existing.Start < slotEnd);

                    if (!hasConflict)
                    {
                        availableTimes.Add(TimeOnly.FromDateTime(slotStart));
                    }
                }
            }

            var orderedUniqueTimes = availableTimes.Distinct().OrderBy(t => t).ToList();
            if (orderedUniqueTimes.Count > 0)
            {
                results.Add(new AvailableSlotDto
                {
                    VeterinarianId = vet.Id,
                    VeterinarianFullName = vet.FullName,
                    VeterinarianTitle = vet.Title,
                    Date = date,
                    AvailableStartTimes = orderedUniqueTimes
                });
            }
        }

        return ServiceResult<List<AvailableSlotDto>>.Success(results);
    }

    public async Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(
        CreateAppointmentDto dto,
        string currentUserId,
        bool isAdmin)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<AppointmentDto>.Unauthorized("Randevu oluşturmak için oturum açmanız gerekmektedir.");
        }

        // İş kuralı 1: Geçmiş tarih ve saate randevu engellenir.
        if (dto.AppointmentDateTime <= DateTime.Now)
        {
            return ServiceResult<AppointmentDto>.BadRequest("Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
        }

        // İş kuralı 2: Evcil hayvan doğrulaması ve IDOR sahiplik kontrolü.
        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == dto.PetId);

        if (pet is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Seçilen evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return ServiceResult<AppointmentDto>.Forbidden("Yalnızca kendi evcil hayvanınız için randevu alabilirsiniz.");
        }

        // İş kuralı 3: Hizmetin mevcut ve aktif olduğunu doğrula.
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == dto.ServiceId);

        if (service is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Seçilen hizmet bulunamadı.");
        }

        if (!service.IsActive)
        {
            return ServiceResult<AppointmentDto>.BadRequest("Seçilen hizmet şu anda aktif olmadığı için randevu alınamaz.");
        }

        // İş kuralı 4: Hekimin aktif olduğunu ve seçilen hizmeti verebildiğini doğrula.
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId);

        if (vet is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Seçilen veteriner hekim bulunamadı.");
        }

        if (!vet.IsActive)
        {
            return ServiceResult<AppointmentDto>.BadRequest("Seçilen veteriner hekim şu anda aktif olarak görev yapmamaktadır.");
        }

        if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == service.Id))
        {
            return ServiceResult<AppointmentDto>.BadRequest(
                $"{vet.Title} {vet.FullName}, '{service.Name}' hizmetini vermemektedir.");
        }

        // İş kuralı 5: Seçilen saat + hizmet süresi hekimin o günkü müsaitlik aralıkları içinde kalmalıdır.
        var appointmentStart = dto.AppointmentDateTime;
        var appointmentEnd = appointmentStart.AddMinutes(service.DurationMinutes);
        var appointmentDate = DateOnly.FromDateTime(appointmentStart);

        var dayAvailabilities = vet.Availabilities
            .Where(a => a.DayOfWeek == appointmentStart.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToList();

        if (dayAvailabilities.Count == 0)
        {
            return ServiceResult<AppointmentDto>.BadRequest(
                $"{vet.Title} {vet.FullName}, {TurkishDisplayHelper.GetDayName(appointmentStart.DayOfWeek)} günü çalışmamaktadır.");
        }

        var fitsWithinAvailability = appointmentEnd.Date == appointmentStart.Date &&
            dayAvailabilities.Any(a =>
                appointmentDate.ToDateTime(a.StartTime) <= appointmentStart &&
                appointmentEnd <= appointmentDate.ToDateTime(a.EndTime));

        if (!fitsWithinAvailability)
        {
            var hoursSummary = string.Join(", ", dayAvailabilities.Select(a => $"{a.StartTime:HH:mm}-{a.EndTime:HH:mm}"));
            return ServiceResult<AppointmentDto>.BadRequest(
                $"Seçilen saat aralığı ({appointmentStart:HH:mm} - {appointmentEnd:HH:mm}, {service.DurationMinutes} dk) " +
                $"{vet.Title} {vet.FullName} hekiminin {TurkishDisplayHelper.GetDayName(appointmentStart.DayOfWeek)} " +
                $"çalışma saatleri ({hoursSummary}) dışındadır.");
        }

        // İş kuralı 6: Hekimin o günkü aktif randevularıyla (Bekliyor, Onaylandi, Tamamlandi) dakika bazlı çakışma denetimi.
        var dayStart = appointmentDate.ToDateTime(TimeOnly.MinValue);
        var dayEnd = appointmentDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var vetDayAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == vet.Id &&
                        a.AppointmentDateTime >= dayStart &&
                        a.AppointmentDateTime < dayEnd &&
                        BlockingStatuses.Contains(a.Status))
            .Select(a => new
            {
                Start = a.AppointmentDateTime,
                End = a.AppointmentDateTime.AddMinutes(a.DurationMinutes)
            })
            .ToListAsync();

        var conflicting = vetDayAppointments.FirstOrDefault(existing =>
            appointmentStart < existing.End && existing.Start < appointmentEnd);

        if (conflicting is not null)
        {
            return ServiceResult<AppointmentDto>.Conflict(
                $"Seçilen {appointmentStart:HH:mm} - {appointmentEnd:HH:mm} saat aralığı, hekimin " +
                $"{conflicting.Start:HH:mm} - {conflicting.End:HH:mm} saatleri arasındaki mevcut randevusu ile çakışmaktadır.");
        }

        // İş kuralı 7: Randevu anındaki hizmet süresi ve ücret bilgisi kopyalanarak (snapshot) Bekliyor durumunda kaydedilir.
        var appointment = new Appointment
        {
            PetId = pet.Id,
            OwnerId = pet.OwnerId,
            VeterinarianId = vet.Id,
            ServiceId = service.Id,
            AppointmentDateTime = appointmentStart,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Bekliyor,
            CreatedAt = DateTime.Now
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var created = await BuildAppointmentQuery()
            .FirstAsync(a => a.Id == appointment.Id);

        return ServiceResult<AppointmentDto>.Success(MapToAppointmentDto(created));
    }

    public async Task<ServiceResult<List<AppointmentDto>>> GetAppointmentsForUserAsync(string currentUserId, string role)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<List<AppointmentDto>>.Unauthorized("Randevuları görüntülemek için oturum açmanız gerekmektedir.");
        }

        IQueryable<Appointment> query = BuildAppointmentQuery();

        if (IsRole(role, RoleNames.Admin))
        {
            // Admin tüm klinik randevularını görüntüleyebilir.
        }
        else if (IsRole(role, RoleNames.Veteriner))
        {
            // Veteriner yalnızca kendisine atanmış randevuları görebilir.
            query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == currentUserId);
        }
        else if (IsRole(role, RoleNames.Uye))
        {
            // Üye yalnızca kendi oluşturduğu / hayvanına ait randevuları görebilir.
            query = query.Where(a => a.OwnerId == currentUserId);
        }
        else
        {
            return ServiceResult<List<AppointmentDto>>.Forbidden("Randevuları görüntülemek için geçerli bir rolünüz bulunmamaktadır.");
        }

        var appointments = await query
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToListAsync();

        return ServiceResult<List<AppointmentDto>>.Success(appointments.Select(MapToAppointmentDto).ToList());
    }

    public async Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(int id, string currentUserId, string role)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<AppointmentDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var appointment = await BuildAppointmentQuery()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Randevu kaydı bulunamadı.");
        }

        if (!CanViewAppointment(appointment, currentUserId, role))
        {
            return ServiceResult<AppointmentDto>.Forbidden("Bu randevu kaydını görüntüleme yetkiniz yok.");
        }

        return ServiceResult<AppointmentDto>.Success(MapToAppointmentDto(appointment));
    }

    public async Task<ServiceResult<AppointmentDto>> ApproveAppointmentAsync(int id, string currentUserId, string role)
    {
        var appointment = await BuildTrackedAppointmentQuery()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Onaylanacak randevu bulunamadı.");
        }

        // Yetki kuralı: Sadece Admin veya randevunun ilgili Veteriner hekimi onaylayabilir.
        if (!IsAdminOrAssignedVeterinarian(appointment, currentUserId, role))
        {
            return ServiceResult<AppointmentDto>.Forbidden("Bu randevuyu onaylama yetkiniz yok.");
        }

        if (appointment.Status != AppointmentStatus.Bekliyor)
        {
            return ServiceResult<AppointmentDto>.BadRequest(
                $"Sadece 'Bekliyor' durumundaki randevular onaylanabilir (mevcut durum: {TurkishDisplayHelper.GetAppointmentStatusDisplay(appointment.Status)}).");
        }

        appointment.Status = AppointmentStatus.Onaylandi;
        await _context.SaveChangesAsync();

        return ServiceResult<AppointmentDto>.Success(MapToAppointmentDto(appointment));
    }

    public async Task<ServiceResult<AppointmentDto>> RejectAppointmentAsync(int id, string currentUserId, string role)
    {
        var appointment = await BuildTrackedAppointmentQuery()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Reddedilecek randevu bulunamadı.");
        }

        // Yetki kuralı: Sadece Admin veya randevunun ilgili Veteriner hekimi reddedebilir.
        if (!IsAdminOrAssignedVeterinarian(appointment, currentUserId, role))
        {
            return ServiceResult<AppointmentDto>.Forbidden("Bu randevuyu reddetme yetkiniz yok.");
        }

        if (appointment.Status != AppointmentStatus.Bekliyor)
        {
            return ServiceResult<AppointmentDto>.BadRequest(
                $"Sadece 'Bekliyor' durumundaki randevular reddedilebilir (mevcut durum: {TurkishDisplayHelper.GetAppointmentStatusDisplay(appointment.Status)}).");
        }

        appointment.Status = AppointmentStatus.Reddedildi;
        await _context.SaveChangesAsync();

        return ServiceResult<AppointmentDto>.Success(MapToAppointmentDto(appointment));
    }

    public async Task<ServiceResult<AppointmentDto>> CompleteAppointmentAsync(
        int id,
        string examinationNotes,
        string currentUserId,
        string role)
    {
        var appointment = await BuildTrackedAppointmentQuery()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Tamamlanacak randevu bulunamadı.");
        }

        // Yetki kuralı: Sadece Admin veya randevunun ilgili Veteriner hekimi muayene notu girip tamamlayabilir.
        if (!IsAdminOrAssignedVeterinarian(appointment, currentUserId, role))
        {
            return ServiceResult<AppointmentDto>.Forbidden("Bu randevuyu tamamlama veya muayene notu girme yetkiniz yok.");
        }

        if (appointment.Status != AppointmentStatus.Onaylandi &&
            appointment.Status != AppointmentStatus.Tamamlandi)
        {
            return ServiceResult<AppointmentDto>.BadRequest(
                "Muayene notu girilip tamamlanabilmesi için randevunun 'Onaylandı' (veya not güncellemesi için 'Tamamlandı') durumunda olması gerekir.");
        }

        var trimmedNotes = examinationNotes?.Trim();
        if (trimmedNotes is not null && trimmedNotes.Length > 1000)
        {
            return ServiceResult<AppointmentDto>.BadRequest("Muayene notu en fazla 1000 karakter olabilir.");
        }

        appointment.ExaminationNotes = string.IsNullOrWhiteSpace(trimmedNotes) ? null : trimmedNotes;
        appointment.Status = AppointmentStatus.Tamamlandi;

        await _context.SaveChangesAsync();

        return ServiceResult<AppointmentDto>.Success(MapToAppointmentDto(appointment));
    }

    public async Task<ServiceResult<AppointmentDto>> CancelAppointmentAsync(int id, string currentUserId, string role)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<AppointmentDto>.Unauthorized("Randevu iptali için oturum açmanız gerekmektedir.");
        }

        var appointment = await BuildTrackedAppointmentQuery()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("İptal edilecek randevu bulunamadı.");
        }

        // Yetki kuralı: Admin tüm randevuları, Veteriner kendi randevusunu, Üye yalnızca kendi randevusunu iptal edebilir.
        if (!CanViewAppointment(appointment, currentUserId, role))
        {
            return ServiceResult<AppointmentDto>.Forbidden("Bu randevuyu iptal etme yetkiniz yok.");
        }

        if (appointment.Status != AppointmentStatus.Bekliyor &&
            appointment.Status != AppointmentStatus.Onaylandi)
        {
            return ServiceResult<AppointmentDto>.BadRequest(
                $"Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevular iptal edilebilir (mevcut durum: {TurkishDisplayHelper.GetAppointmentStatusDisplay(appointment.Status)}).");
        }

        appointment.Status = AppointmentStatus.Iptal;
        await _context.SaveChangesAsync();

        return ServiceResult<AppointmentDto>.Success(MapToAppointmentDto(appointment));
    }

    public async Task<ServiceResult<bool>> DeleteAppointmentAsync(int id)
    {
        var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
        {
            return ServiceResult<bool>.NotFound("Silinecek randevu kaydı bulunamadı.");
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Success(true);
    }

    private IQueryable<Appointment> BuildAppointmentQuery() =>
        BuildTrackedAppointmentQuery().AsNoTracking();

    private IQueryable<Appointment> BuildTrackedAppointmentQuery() =>
        _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service);

    private static bool CanViewAppointment(Appointment appointment, string currentUserId, string role)
    {
        if (IsRole(role, RoleNames.Admin))
            return true;

        if (IsRole(role, RoleNames.Veteriner))
            return appointment.Veterinarian is not null && appointment.Veterinarian.UserId == currentUserId;

        if (IsRole(role, RoleNames.Uye))
            return appointment.OwnerId == currentUserId;

        return false;
    }

    private static bool IsAdminOrAssignedVeterinarian(Appointment appointment, string currentUserId, string role)
    {
        if (IsRole(role, RoleNames.Admin))
            return true;

        if (IsRole(role, RoleNames.Veteriner))
            return appointment.Veterinarian is not null && appointment.Veterinarian.UserId == currentUserId;

        return false;
    }

    private static bool IsRole(string? role, string expectedRole) =>
        string.Equals(role, expectedRole, StringComparison.OrdinalIgnoreCase);

    private static AppointmentDto MapToAppointmentDto(Appointment a) => new()
    {
        Id = a.Id,
        PetId = a.PetId,
        PetName = a.Pet?.Name ?? string.Empty,
        PetSpecies = a.Pet?.Species ?? string.Empty,
        OwnerId = a.OwnerId,
        OwnerFullName = a.Owner?.FullName ?? string.Empty,
        OwnerEmail = a.Owner?.Email ?? string.Empty,
        VeterinarianId = a.VeterinarianId,
        VeterinarianFullName = a.Veterinarian?.FullName ?? string.Empty,
        VeterinarianTitle = a.Veterinarian?.Title ?? string.Empty,
        ServiceId = a.ServiceId,
        ServiceName = a.Service?.Name ?? string.Empty,
        AppointmentDateTime = a.AppointmentDateTime,
        DurationMinutes = a.DurationMinutes,
        Price = a.Price,
        Status = a.Status,
        StatusDisplay = TurkishDisplayHelper.GetAppointmentStatusDisplay(a.Status),
        ExaminationNotes = a.ExaminationNotes,
        CreatedAt = a.CreatedAt
    };
}
