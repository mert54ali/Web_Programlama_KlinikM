namespace KlinikM.Data;

/// <summary>
/// Uygulama genelinde kullanılan Identity rol adlarını tek merkezden yönetmek için sabitler sınıfı.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] All = [Admin, Veteriner, Uye];
}
