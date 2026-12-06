using KlinikM.Data;
using KlinikM.DTOs;
using KlinikM.DTOs.Common;
using KlinikM.Models;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Services;

/// <summary>
/// Evcil hayvan CRUD işlemlerini, üye sahiplik (IDOR) kontrollerini ve
/// güvenli dosya yükleme/temizleme işlemlerini yöneten servis.
/// </summary>
public class PetService : IPetService
{
    private const long MaxPhotoSizeBytes = 5 * 1024 * 1024; // 5 MB
    private const string PetUploadsRelativePrefix = "/uploads/pets/";

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public PetService(
        ApplicationDbContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<ServiceResult<List<PetDto>>> GetPetsAsync(string currentUserId, bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<List<PetDto>>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .AsQueryable();

        // IDOR Kuralı: Üye rolündeki kullanıcı yalnızca kendi sahip olduğu evcil hayvanları listeleyebilir.
        if (!isAdminOrVet)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        var pets = await query
            .OrderBy(p => p.Name)
            .ToListAsync();

        return ServiceResult<List<PetDto>>.Success(pets.Select(MapToPetDto).ToList());
    }

    public async Task<ServiceResult<PetDto>> GetPetByIdAsync(int id, string currentUserId, bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<PetDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null)
        {
            return ServiceResult<PetDto>.NotFound("Evcil hayvan kaydı bulunamadı.");
        }

        // IDOR Kuralı: Üye başka bir kullanıcıya ait hayvan ID'si gönderirse Forbidden döner.
        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<PetDto>.Forbidden("Bu evcil hayvan kaydını görüntüleme yetkiniz yok.");
        }

        return ServiceResult<PetDto>.Success(MapToPetDto(pet));
    }

    public async Task<ServiceResult<PetDto>> CreatePetAsync(
        CreateUpdatePetDto dto,
        string currentUserId,
        bool isAdminOrVet,
        IFormFile? photoFile = null)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<PetDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var validationError = ValidatePetDto(dto);
        if (validationError is not null)
        {
            return ServiceResult<PetDto>.BadRequest(validationError);
        }

        // IDOR Kuralı: Üye başka bir kullanıcı adına evcil hayvan ekleyemez.
        string targetOwnerId;
        if (isAdminOrVet && !string.IsNullOrWhiteSpace(dto.OwnerId))
        {
            var ownerExists = await _context.Users.AnyAsync(u => u.Id == dto.OwnerId.Trim());
            if (!ownerExists)
            {
                return ServiceResult<PetDto>.NotFound("Seçilen hayvan sahibi kullanıcı bulunamadı.");
            }

            targetOwnerId = dto.OwnerId.Trim();
        }
        else
        {
            if (!isAdminOrVet &&
                !string.IsNullOrWhiteSpace(dto.OwnerId) &&
                dto.OwnerId.Trim() != currentUserId)
            {
                return ServiceResult<PetDto>.Forbidden("Başka bir kullanıcı adına evcil hayvan kaydı oluşturamazsınız.");
            }

            targetOwnerId = currentUserId;
        }

        string? savedPhotoPath = null;
        if (photoFile is not null && photoFile.Length > 0)
        {
            var photoResult = await SavePetPhotoAsync(photoFile);
            if (!photoResult.IsSuccess)
            {
                return ServiceResult<PetDto>.Failure(photoResult.ErrorMessage!, photoResult.ErrorType);
            }

            savedPhotoPath = photoResult.Data;
        }

        var pet = new Pet
        {
            OwnerId = targetOwnerId,
            Name = dto.Name.Trim(),
            Species = dto.Species.Trim(),
            Breed = dto.Breed.Trim(),
            BirthDate = dto.BirthDate,
            WeightKg = dto.WeightKg,
            PhotoPath = savedPhotoPath
        };

        try
        {
            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();
        }
        catch
        {
            // Veritabanı kaydı başarısız olursa diske yazılan yeni fotoğrafı temizle.
            DeletePetPhoto(savedPhotoPath);
            throw;
        }

        return await GetPetByIdAsync(pet.Id, currentUserId, isAdminOrVet);
    }

    public async Task<ServiceResult<PetDto>> UpdatePetAsync(
        int id,
        CreateUpdatePetDto dto,
        string currentUserId,
        bool isAdminOrVet,
        IFormFile? photoFile = null)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<PetDto>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var validationError = ValidatePetDto(dto);
        if (validationError is not null)
        {
            return ServiceResult<PetDto>.BadRequest(validationError);
        }

        var pet = await _context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null)
        {
            return ServiceResult<PetDto>.NotFound("Güncellenecek evcil hayvan kaydı bulunamadı.");
        }

        // IDOR Kuralı: Üye yalnızca kendi evcil hayvanını güncelleyebilir.
        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<PetDto>.Forbidden("Bu evcil hayvan kaydını güncelleme yetkiniz yok.");
        }

        string? oldPhotoPath = pet.PhotoPath;
        string? newPhotoPath = null;

        if (photoFile is not null && photoFile.Length > 0)
        {
            var photoResult = await SavePetPhotoAsync(photoFile);
            if (!photoResult.IsSuccess)
            {
                return ServiceResult<PetDto>.Failure(photoResult.ErrorMessage!, photoResult.ErrorType);
            }

            newPhotoPath = photoResult.Data;
        }

        pet.Name = dto.Name.Trim();
        pet.Species = dto.Species.Trim();
        pet.Breed = dto.Breed.Trim();
        pet.BirthDate = dto.BirthDate;
        pet.WeightKg = dto.WeightKg;

        if (newPhotoPath is not null)
        {
            pet.PhotoPath = newPhotoPath;
        }
        else if (dto.RemovePhoto)
        {
            pet.PhotoPath = null;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            DeletePetPhoto(newPhotoPath);
            throw;
        }

        // Veritabanı güncellemesi başarılı olduktan sonra eski fotoğrafı diskten temizle.
        if (newPhotoPath is not null || dto.RemovePhoto)
        {
            DeletePetPhoto(oldPhotoPath);
        }

        return ServiceResult<PetDto>.Success(MapToPetDto(pet));
    }

    public async Task<ServiceResult<bool>> DeletePetAsync(int id, string currentUserId, bool isAdminOrVet)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return ServiceResult<bool>.Unauthorized("Bu işlem için oturum açmanız gerekmektedir.");
        }

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id);
        if (pet is null)
        {
            return ServiceResult<bool>.NotFound("Silinecek evcil hayvan kaydı bulunamadı.");
        }

        // IDOR Kuralı: Üye yalnızca kendi evcil hayvanını silebilir.
        if (!isAdminOrVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<bool>.Forbidden("Bu evcil hayvan kaydını silme yetkiniz yok.");
        }

        // Veri bütünlüğü kuralı: Randevusu olan evcil hayvan fiziksel olarak silinemez.
        var hasAppointments = await _context.Appointments.AnyAsync(a => a.PetId == id);
        if (hasAppointments)
        {
            return ServiceResult<bool>.Conflict(
                "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.");
        }

        var photoPathToDelete = pet.PhotoPath;

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();

        // Kayıt silindikten sonra varsa ilişkili fotoğraf dosyasını diskten kaldır.
        DeletePetPhoto(photoPathToDelete);

        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<string>> SavePetPhotoAsync(IFormFile photoFile)
    {
        if (photoFile is null || photoFile.Length == 0)
        {
            return ServiceResult<string>.BadRequest("Yüklenecek fotoğraf dosyası boş olamaz.");
        }

        // Güvenlik kuralı 1: Maksimum 5 MB boyut sınırı.
        if (photoFile.Length > MaxPhotoSizeBytes)
        {
            return ServiceResult<string>.BadRequest("Fotoğraf boyutu en fazla 5 MB olabilir.");
        }

        // Güvenlik kuralı 2: Yalnızca izin verilen görsel dosya uzantıları kabul edilir.
        var extension = Path.GetExtension(photoFile.FileName)?.ToLowerInvariant();
        if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
        {
            return ServiceResult<string>.BadRequest(
                "Yalnızca .jpg, .jpeg, .png ve .webp formatındaki fotoğraf dosyaları yüklenebilir.");
        }

        // Güvenlik kuralı 3: Dosya içeriğinin gerçek görsel imzasını (magic bytes) doğrula.
        if (!await HasValidImageSignatureAsync(photoFile, extension))
        {
            return ServiceResult<string>.BadRequest(
                "Yüklenen dosya geçerli bir JPEG, PNG veya WEBP görseli değildir.");
        }

        var webRoot = string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? Path.Combine(_environment.ContentRootPath, "wwwroot")
            : _environment.WebRootPath;

        var uploadsDirectory = Path.Combine(webRoot, "uploads", "pets");
        Directory.CreateDirectory(uploadsDirectory);

        // Güvenlik kuralı 4: Orijinal dosya adı yerine benzersiz GUID adı kullanarak path traversal engellenir.
        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
        var fullFilePath = Path.Combine(uploadsDirectory, uniqueFileName);

        await using var stream = new FileStream(fullFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await photoFile.CopyToAsync(stream);

        return ServiceResult<string>.Success($"{PetUploadsRelativePrefix}{uniqueFileName}");
    }

    public void DeletePetPhoto(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) ||
            !photoPath.StartsWith(PetUploadsRelativePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(photoPath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        var webRoot = string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? Path.Combine(_environment.ContentRootPath, "wwwroot")
            : _environment.WebRootPath;

        var fullFilePath = Path.Combine(webRoot, "uploads", "pets", fileName);
        if (File.Exists(fullFilePath))
        {
            File.Delete(fullFilePath);
        }
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string extension)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));

        return extension switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 &&
                                 header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => bytesRead >= 12 &&
                       header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                       header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }

    private static string? ValidatePetDto(CreateUpdatePetDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return "Evcil hayvan adı zorunludur.";

        if (string.IsNullOrWhiteSpace(dto.Species))
            return "Tür bilgisi zorunludur.";

        if (string.IsNullOrWhiteSpace(dto.Breed))
            return "Irk bilgisi zorunludur.";

        if (dto.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return "Doğum tarihi bugünden ileri bir tarih olamaz.";

        if (dto.WeightKg < 0.1 || dto.WeightKg > 200)
            return "Ağırlık 0.1 ile 200 kg arasında olmalıdır.";

        return null;
    }

    private static PetDto MapToPetDto(Pet pet) => new()
    {
        Id = pet.Id,
        OwnerId = pet.OwnerId,
        OwnerFullName = pet.Owner?.FullName ?? string.Empty,
        OwnerEmail = pet.Owner?.Email ?? string.Empty,
        Name = pet.Name,
        Species = pet.Species,
        Breed = pet.Breed,
        BirthDate = pet.BirthDate,
        WeightKg = pet.WeightKg,
        PhotoPath = pet.PhotoPath
    };
}
