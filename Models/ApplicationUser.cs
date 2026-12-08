using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace KlinikM.Models;

/// <summary>
/// Sistemdeki tüm kullanıcıları (Admin, Veteriner Hekim ve Üye/Hayvan Sahibi) temsil eden
/// özelleştirilmiş ASP.NET Core Identity kullanıcı varlığıdır.
/// Her kullanıcı oluşturulduğunda MCP (Model Context Protocol) entegrasyonu için
/// kriptografik olarak güvenli ve benzersiz bir API anahtarı otomatik atanır.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Kullanıcının adı ve soyadı.
    /// </summary>
    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Kullanıcının harici MCP istemcileri üzerinden güvenli kimlik doğrulaması yapabilmesi için
    /// otomatik üretilen 64 karakterlik benzersiz hex anahtar.
    /// </summary>
    [Required]
    [StringLength(64)]
    [Display(Name = "MCP API Anahtarı")]
    public string McpApiKey { get; set; } = GenerateMcpApiKey();

    /// <summary>
    /// Kullanıcı veteriner hekim rolündeyse ilgili hekim profil kaydı (1-1 ilişki).
    /// </summary>
    public Veterinarian? VeterinarianProfile { get; set; }

    /// <summary>
    /// Kullanıcının (üyenin) sahip olduğu evcil hayvanların listesi.
    /// </summary>
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    /// <summary>
    /// Kullanıcının (üyenin) oluşturduğu randevuların listesi.
    /// </summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    /// <summary>
    /// 256-bit (32 bayt) rastgele veri kullanarak benzersiz ve güvenli bir hex token üretir.
    /// </summary>
    public static string GenerateMcpApiKey()
    {
        return Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
    }
}
