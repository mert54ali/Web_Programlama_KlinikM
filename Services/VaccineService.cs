using System.Globalization;
using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Models;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Services;

/// <summary>
/// Aşı kayıtlarının CRUD işlemleri, IDOR yetkilendirme denetimi ve
/// LINQ tabanlı geçmiş/yaklaşan aşı takvimi hesaplamalarını yürüten servis.
/// </summary>
public class VaccineService : IVaccineService
{
    private readonly ApplicationDbContext _context;

    public VaccineService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<VaccineRecordDto>>> GetVaccineRecordsByPetAsync(
        int petId,
        string currentUserId,
        bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<List<VaccineRecordDto>>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return ServiceResult<List<VaccineRecordDto>>.NotFound("Evcil hayvan kaydı bulunamadı.");
        }

        // Yetki kuralı: Üye yalnızca kendi evcil hayvanının aşı kayıtlarını görüntüleyebilir.
        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<List<VaccineRecordDto>>.Forbidden("Bu evcil hayvanın aşı kayıtlarını görüntüleme yetkiniz yok.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        var records = await _context.VaccineRecords
            .AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

        var dtos = records.Select(v => MapToVaccineRecordDto(v, pet, today)).ToList();
        return ServiceResult<List<VaccineRecordDto>>.Success(dtos);
    }

    public async Task<ServiceResult<VaccineRecordDto>> GetVaccineRecordByIdAsync(
        int id,
        string currentUserId,
        bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<VaccineRecordDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var record = await _context.VaccineRecords
            .AsNoTracking()
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record is null || record.Pet is null)
        {
            return ServiceResult<VaccineRecordDto>.NotFound("Aşı kaydı bulunamadı.");
        }

        if (!isAdminOrVet && record.Pet.OwnerId != currentUserId)
        {
            return ServiceResult<VaccineRecordDto>.Forbidden("Bu aşı kaydına erişim yetkiniz yok.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        return ServiceResult<VaccineRecordDto>.Success(MapToVaccineRecordDto(record, record.Pet, today));
    }

    public async Task<ServiceResult<VaccineRecordDto>> CreateVaccineRecordAsync(
        CreateUpdateVaccineRecordDto dto,
        string currentUserId,
        bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<VaccineRecordDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var validationError = ValidateVaccineDto(dto);
        if (validationError is not null)
        {
            return ServiceResult<VaccineRecordDto>.BadRequest(validationError);
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == dto.PetId);

        if (pet is null)
        {
            return ServiceResult<VaccineRecordDto>.NotFound("Aşı eklenecek evcil hayvan bulunamadı.");
        }

        // Yetki kuralı: Admin ve Veteriner tüm hayvanlara, Üye ise sadece kendi hayvanına aşı kaydı ekleyebilir.
        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<VaccineRecordDto>.Forbidden("Başka bir kullanıcıya ait evcil hayvana aşı kaydı ekleyemezsiniz.");
        }

        var record = new VaccineRecord
        {
            PetId = dto.PetId,
            VaccineName = dto.VaccineName.Trim(),
            AdministeredDate = dto.AdministeredDate,
            NextDueDate = dto.NextDueDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _context.VaccineRecords.Add(record);
        await _context.SaveChangesAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        return ServiceResult<VaccineRecordDto>.Success(MapToVaccineRecordDto(record, pet, today));
    }

    public async Task<ServiceResult<VaccineRecordDto>> UpdateVaccineRecordAsync(
        int id,
        CreateUpdateVaccineRecordDto dto,
        string currentUserId,
        bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<VaccineRecordDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var validationError = ValidateVaccineDto(dto);
        if (validationError is not null)
        {
            return ServiceResult<VaccineRecordDto>.BadRequest(validationError);
        }

        var record = await _context.VaccineRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record is null || record.Pet is null)
        {
            return ServiceResult<VaccineRecordDto>.NotFound("Güncellenecek aşı kaydı bulunamadı.");
        }

        // Yetki kuralı: Üye yalnızca kendi evcil hayvanının aşı kaydını düzenleyebilir.
        if (!isAdminOrVet && record.Pet.OwnerId != currentUserId)
        {
            return ServiceResult<VaccineRecordDto>.Forbidden("Bu aşı kaydını düzenleme yetkiniz yok.");
        }

        var targetPet = record.Pet;
        if (dto.PetId != record.PetId)
        {
            var newPet = await _context.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == dto.PetId);

            if (newPet is null)
            {
                return ServiceResult<VaccineRecordDto>.NotFound("Seçilen evcil hayvan bulunamadı.");
            }

            if (!isAdminOrVet && newPet.OwnerId != currentUserId)
            {
                return ServiceResult<VaccineRecordDto>.Forbidden("Aşı kaydını başka bir kullanıcının evcil hayvanına taşıyamazsınız.");
            }

            record.PetId = newPet.Id;
            targetPet = newPet;
        }

        record.VaccineName = dto.VaccineName.Trim();
        record.AdministeredDate = dto.AdministeredDate;
        record.NextDueDate = dto.NextDueDate;
        record.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        await _context.SaveChangesAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        return ServiceResult<VaccineRecordDto>.Success(MapToVaccineRecordDto(record, targetPet, today));
    }

    public async Task<ServiceResult<bool>> DeleteVaccineRecordAsync(int id, string currentUserId, bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<bool>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var record = await _context.VaccineRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record is null || record.Pet is null)
        {
            return ServiceResult<bool>.NotFound("Silinecek aşı kaydı bulunamadı.");
        }

        // Yetki kuralı: Üye yalnızca kendi evcil hayvanının aşı kaydını silebilir.
        if (!isAdminOrVet && record.Pet.OwnerId != currentUserId)
        {
            return ServiceResult<bool>.Forbidden("Bu aşı kaydını silme yetkiniz yok.");
        }

        _context.VaccineRecords.Remove(record);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleAsync(
        int petId,
        string currentUserId,
        bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<PetVaccineScheduleDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccineRecords)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return ServiceResult<PetVaccineScheduleDto>.NotFound("Evcil hayvan kaydı bulunamadı.");
        }

        // IDOR Kuralı: Üye başka bir kullanıcının hayvanının aşı takvimini göremez.
        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<PetVaccineScheduleDto>.Forbidden("Bu evcil hayvanın aşı takvimini görüntüleme yetkiniz yok.");
        }

        return ServiceResult<PetVaccineScheduleDto>.Success(BuildScheduleDto(pet));
    }

    public async Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleByNameAsync(
        string petName,
        string ownerUserId)
    {
        if (string.IsNullOrWhiteSpace(ownerUserId))
        {
            return ServiceResult<PetVaccineScheduleDto>.Unauthorized("Kullanıcı kimliği doğrulanamadı.");
        }

        if (string.IsNullOrWhiteSpace(petName))
        {
            return ServiceResult<PetVaccineScheduleDto>.BadRequest("Evcil hayvan adı belirtilmelidir.");
        }

        var searchName = petName.Trim();

        // MCP Güvenlik İzolasyonu: Yalnızca oturum sahibi kullanıcının kendi hayvanları taranır.
        // SQLite'ta Türkçe karakter (İ/ı/Ş/ş vb.) duyarlılığını eksiksiz yönetmek için eşleştirme C# kültür kurallarıyla yapılır.
        var ownerPets = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccineRecords)
            .Where(p => p.OwnerId == ownerUserId)
            .ToListAsync();

        var matchedPet = ownerPets.FirstOrDefault(p =>
            string.Equals(p.Name.Trim(), searchName, StringComparison.OrdinalIgnoreCase) ||
            TurkishDisplayHelper.TurkishCulture.CompareInfo.Compare(
                p.Name.Trim(), searchName, CompareOptions.IgnoreCase) == 0);

        if (matchedPet is null)
        {
            return ServiceResult<PetVaccineScheduleDto>.NotFound(
                $"Hesabınıza kayıtlı '{searchName}' adında bir evcil hayvan bulunamadı.");
        }

        return ServiceResult<PetVaccineScheduleDto>.Success(BuildScheduleDto(matchedPet));
    }

    /// <summary>
    /// LINQ kullanarak aşı kayıtlarını yaklaşan (NextDueDate >= Bugün) ve geçmiş olarak iki ayrı listeye ayırır.
    /// </summary>
    private static PetVaccineScheduleDto BuildScheduleDto(Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var upcomingVaccines = pet.VaccineRecords
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => MapToVaccineRecordDto(v, pet, today))
            .ToList();

        var pastVaccines = pet.VaccineRecords
            .Where(v => !v.NextDueDate.HasValue || v.NextDueDate.Value < today)
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => MapToVaccineRecordDto(v, pet, today))
            .ToList();

        return new PetVaccineScheduleDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            OwnerId = pet.OwnerId,
            OwnerFullName = pet.Owner?.FullName ?? string.Empty,
            PastVaccines = pastVaccines,
            UpcomingVaccines = upcomingVaccines
        };
    }

    private static string? ValidateVaccineDto(CreateUpdateVaccineRecordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.VaccineName))
            return "Aşı adı zorunludur.";

        if (dto.NextDueDate.HasValue && dto.NextDueDate.Value < dto.AdministeredDate)
            return "Sonraki hatırlatma tarihi uygulama tarihinden önce olamaz.";

        return null;
    }

    private static VaccineRecordDto MapToVaccineRecordDto(VaccineRecord record, Pet pet, DateOnly today)
    {
        var isUpcoming = record.NextDueDate.HasValue && record.NextDueDate.Value >= today;
        var isOverdue = record.NextDueDate.HasValue && record.NextDueDate.Value < today;

        return new VaccineRecordDto
        {
            Id = record.Id,
            PetId = record.PetId,
            PetName = pet.Name,
            OwnerId = pet.OwnerId,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDueDate = record.NextDueDate,
            Notes = record.Notes,
            IsUpcoming = isUpcoming,
            IsOverdue = isOverdue
        };
    }
}
