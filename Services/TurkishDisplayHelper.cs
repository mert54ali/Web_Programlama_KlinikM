using System.Globalization;
using KlinikM.Models;

namespace KlinikM.Services;

/// <summary>
/// Servis katmanı genelinde Türkçe gün adları, randevu durum metinleri ve Türkçe kültür karşılaştırması
/// için kullanılan ortak yardımcı sınıf.
/// </summary>
internal static class TurkishDisplayHelper
{
    public static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    public static string GetDayName(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => dayOfWeek.ToString()
    };

    /// <summary>
    /// Pazartesi=1 ... Pazar=7 olacak şekilde haftalık sıralama anahtarı üretir.
    /// </summary>
    public static int GetMondayFirstSortOrder(DayOfWeek dayOfWeek) =>
        dayOfWeek == DayOfWeek.Sunday ? 7 : (int)dayOfWeek;

    public static string GetAppointmentStatusDisplay(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "Bekliyor",
        AppointmentStatus.Onaylandi => "Onaylandı",
        AppointmentStatus.Reddedildi => "Reddedildi",
        AppointmentStatus.Tamamlandi => "Tamamlandı",
        AppointmentStatus.Iptal => "İptal",
        _ => status.ToString()
    };
}
