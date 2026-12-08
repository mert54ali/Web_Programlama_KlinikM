namespace KlinikM.ViewModels.Member;

/// <summary>
/// Giriş yapan kullanıcının profil bilgilerini ve MCP erişim anahtarını görüntüleyen görünüm modeli.
/// </summary>
public class ProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public List<string> Roles { get; set; } = new();
    public string McpApiKey { get; set; } = string.Empty;
}
