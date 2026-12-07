using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using KlinikM.DTOs;
using KlinikM.Services;
using ModelContextProtocol.Server;

namespace KlinikM.Mcp;

/// <summary>
/// Klinik M veteriner kliniğinin yapay zekâ asistanlarına (MCP istemcilerine) sunduğu araçları barındırır.
/// Tüm iş mantığı ve IDOR güvenlik denetimleri Faz 3'teki ortak servis katmanı üzerinden yürütülür.
/// </summary>
[McpServerToolType]
public class KlinikMTools
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly string[] SupportedDateTimeFormats =
    [
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "dd.MM.yyyy HH:mm"
    ];

    private readonly IClinicService _clinicService;
    private readonly IPetService _petService;
    private readonly IVaccineService _vaccineService;
    private readonly IAppointmentService _appointmentService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikMTools(
        IClinicService clinicService,
        IPetService petService,
        IVaccineService vaccineService,
        IAppointmentService appointmentService,
        IHttpContextAccessor httpContextAccessor)
    {
        _clinicService = clinicService;
        _petService = petService;
        _vaccineService = vaccineService;
        _appointmentService = appointmentService;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Araç 1: Klinikte aktif olarak sunulan veterinerlik hizmetlerini listeler.
    /// </summary>
    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinik M veteriner kliniğinde sunulan aktif hizmetleri ID, ad, açıklama, süre (dakika) ve ücret (TL) bilgileriyle listeler.")]
    public async Task<string> HizmetleriListeleAsync()
    {
        var result = await _clinicService.GetAllServicesAsync(onlyActive: true);
        if (!result.IsSuccess || result.Data is null)
        {
            return result.ErrorMessage ?? "Hizmet listesi alınamadı.";
        }

        var payload = result.Data.Select(s => new
        {
            hizmetId = s.Id,
            ad = s.Name,
            aciklama = s.Description,
            sureDakika = s.DurationMinutes,
            ucretTL = s.Price
        });

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    /// <summary>
    /// Araç 2: Belirli bir hizmet ve tarih için uygun veteriner hekimleri ve boş saatleri hesaplar.
    /// </summary>
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ID'si ve YYYY-MM-DD formatındaki tarih için uygun veteriner hekimleri ve boş randevu başlangıç saatlerini döner.")]
    public async Task<string> UygunSaatlerAsync(
        [Description("Hizmetin benzersiz ID numarası (hizmetleri_listele aracından öğrenilebilir).")] int hizmetId,
        [Description("Randevu tarihi (YYYY-MM-DD formatında, örn. 2026-12-10).")] string tarih)
    {
        if (string.IsNullOrWhiteSpace(tarih) ||
            !DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return "Geçersiz tarih formatı. Lütfen tarihi YYYY-MM-DD formatında giriniz (örnek: 2026-12-10).";
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!result.IsSuccess || result.Data is null)
        {
            return result.ErrorMessage ?? "Uygun randevu saatleri sorgulanamadı.";
        }

        if (result.Data.Count == 0)
        {
            return $"{parsedDate:yyyy-MM-dd} tarihinde seçilen hizmet için uygun veteriner hekim veya boş randevu saati bulunmamaktadır.";
        }

        var payload = new
        {
            tarih = parsedDate.ToString("yyyy-MM-dd"),
            hizmetId,
            uygunHekimler = result.Data.Select(slot => new
            {
                veterinerId = slot.VeterinarianId,
                hekim = $"{slot.VeterinarianTitle} {slot.VeterinarianFullName}",
                bosSaatler = slot.FormattedStartTimes
            })
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    /// <summary>
    /// Araç 3: Kimliği doğrulanmış kullanıcının yalnızca kendi evcil hayvanının geçmiş ve yaklaşan aşılarını döner.
    /// </summary>
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kimliği doğrulanmış kullanıcının yalnızca kendi evcil hayvanları içinden adı verilen hayvanın geçmiş ve yaklaşan aşı takvimini getirir.")]
    public async Task<string> AsiTakvimiAsync(
        [Description("Kullanıcıya ait evcil hayvanın adı (büyük/küçük harf duyarsız, örn. Pamuk).")] string hayvanAdi)
    {
        var currentUserId = GetAuthenticatedUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return "Kimlik doğrulama bilgisi bulunamadı. Lütfen geçerli bir MCP API anahtarı ile bağlanınız.";
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return "Lütfen aşı takvimini sorgulamak istediğiniz evcil hayvanın adını belirtiniz.";
        }

        var result = await _vaccineService.GetPetVaccineScheduleByNameAsync(hayvanAdi, currentUserId);
        if (!result.IsSuccess || result.Data is null)
        {
            // Bilgi sızdırmamak için başka kullanıcıya ait hayvanlar da aynı mesajla karşılanır.
            return "Bu isimde kayıtlı evcil hayvanınız bulunamadı.";
        }

        var schedule = result.Data;
        var payload = new
        {
            hayvanId = schedule.PetId,
            hayvanAdi = schedule.PetName,
            tur = schedule.Species,
            irk = schedule.Breed,
            yaklasanAsilar = schedule.UpcomingVaccines.Select(v => new
            {
                asiAdi = v.VaccineName,
                uygulamaTarihi = v.AdministeredDate.ToString("yyyy-MM-dd"),
                sonrakiHatirlatmaTarihi = v.NextDueDate?.ToString("yyyy-MM-dd"),
                notlar = v.Notes
            }),
            gecmisAsilar = schedule.PastVaccines.Select(v => new
            {
                asiAdi = v.VaccineName,
                uygulamaTarihi = v.AdministeredDate.ToString("yyyy-MM-dd"),
                sonrakiHatirlatmaTarihi = v.NextDueDate?.ToString("yyyy-MM-dd"),
                suresiGectiMi = v.IsOverdue,
                notlar = v.Notes
            })
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    /// <summary>
    /// Araç 4 (Veri Yazan Araç): Kimliği doğrulanmış kullanıcının kendi evcil hayvanı için
    /// çakışma kontrollü yeni randevu oluşturur.
    /// </summary>
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kimliği doğrulanmış kullanıcının kendi evcil hayvanı için belirtilen hizmet, veteriner hekim ve tarih/saatte 'Bekliyor' durumunda yeni randevu oluşturur.")]
    public async Task<string> RandevuOlusturAsync(
        [Description("Kullanıcıya ait evcil hayvanın adı (örn. Pamuk).")] string hayvanAdi,
        [Description("Seçilen hizmetin ID numarası (hizmetleri_listele aracından alınabilir).")] int hizmetId,
        [Description("Seçilen veteriner hekimin ID numarası (uygun_saatler aracından alınabilir).")] int veterinerId,
        [Description("Randevu tarih ve saati ('YYYY-MM-DD HH:mm' veya ISO formatında, örn. 2026-12-10 10:30).")] string tarihSaat)
    {
        var currentUserId = GetAuthenticatedUserId();
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return "Kimlik doğrulama bilgisi bulunamadı. Lütfen geçerli bir MCP API anahtarı ile bağlanınız.";
        }

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return "Lütfen randevu oluşturulacak evcil hayvanın adını belirtiniz.";
        }

        if (!TryParseAppointmentDateTime(tarihSaat, out var appointmentDateTime))
        {
            return "Geçersiz tarih/saat formatı. Lütfen 'YYYY-MM-DD HH:mm' veya ISO formatında giriniz (örnek: 2026-12-10 10:30).";
        }

        // Güvenlik kuralı: IPetService yalnızca oturum sahibi kullanıcının kendi hayvanlarını döner (isAdminOrVet: false).
        var petsResult = await _petService.GetPetsAsync(currentUserId, isAdminOrVet: false);
        if (!petsResult.IsSuccess || petsResult.Data is null)
        {
            return petsResult.ErrorMessage ?? "Evcil hayvan kayıtlarınız okunamadı.";
        }

        var searchName = hayvanAdi.Trim();
        var matchedPet = petsResult.Data.FirstOrDefault(p =>
            string.Equals(p.Name.Trim(), searchName, StringComparison.OrdinalIgnoreCase) ||
            TurkishCulture.CompareInfo.Compare(p.Name.Trim(), searchName, CompareOptions.IgnoreCase) == 0);

        if (matchedPet is null)
        {
            return "Bu isimde kayıtlı evcil hayvanınız bulunamadı. Yalnızca kendi evcil hayvanlarınız için randevu oluşturabilirsiniz.";
        }

        var createResult = await _appointmentService.CreateAppointmentAsync(
            new CreateAppointmentDto
            {
                PetId = matchedPet.Id,
                ServiceId = hizmetId,
                VeterinarianId = veterinerId,
                AppointmentDateTime = appointmentDateTime
            },
            currentUserId,
            isAdmin: false);

        if (!createResult.IsSuccess || createResult.Data is null)
        {
            return createResult.ErrorMessage ?? "Randevu oluşturulamadı.";
        }

        var appt = createResult.Data;
        var payload = new
        {
            mesaj = "Randevunuz 'Bekliyor' durumunda başarıyla oluşturuldu.",
            randevuId = appt.Id,
            hayvan = appt.PetName,
            hizmet = appt.ServiceName,
            hekim = $"{appt.VeterinarianTitle} {appt.VeterinarianFullName}",
            tarihSaat = appt.AppointmentDateTime.ToString("yyyy-MM-dd HH:mm"),
            bitisSaati = appt.EndDateTime.ToString("HH:mm"),
            sureDakika = appt.DurationMinutes,
            ucretTL = appt.Price,
            durum = appt.StatusDisplay
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    private string? GetAuthenticatedUserId() =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static bool TryParseAppointmentDateTime(string? rawValue, out DateTime parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return false;
        }

        var trimmed = rawValue.Trim();

        if (DateTime.TryParseExact(
                trimmed,
                SupportedDateTimeFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out parsed))
        {
            return true;
        }

        return DateTime.TryParse(
            trimmed,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out parsed);
    }
}
