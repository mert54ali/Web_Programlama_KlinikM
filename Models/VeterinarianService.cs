namespace KlinikM.Models;

/// <summary>
/// Veteriner hekimler ile sunulan hizmetler arasındaki çoka-çok (N-N) ilişkiyi kuran
/// ara tablo (join entity) sınıfıdır. Birleşik birincil anahtar (VeterinarianId, ServiceId) kullanır.
/// </summary>
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}
