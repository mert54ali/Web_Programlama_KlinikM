using KlinikM.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Data;

/// <summary>
/// Klinik M uygulamasının Entity Framework Core veritabanı bağlamı.
/// ASP.NET Core Identity tablolarını ve klinik domain tablolarını tek SQLite veritabanında yönetir.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ClinicInfo> ClinicInfos => Set<ClinicInfo>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccineRecord> VaccineRecords => Set<VaccineRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ApplicationUser: McpApiKey alanı benzersiz indeks ile korunur.
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(u => u.McpApiKey).IsUnique();
        });

        // Service: Ücret alanı için decimal hassasiyeti (10 basamak, 2 ondalık).
        builder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(10, 2);
        });

        // Veterinarian: ApplicationUser ile bire-bir ilişki; kullanıcı silinirken kaskad çakışmasını önlemek için Restrict.
        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasIndex(v => v.UserId).IsUnique();

            entity.HasOne(v => v.User)
                .WithOne(u => u.VeterinarianProfile)
                .HasForeignKey<Veterinarian>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // VeterinarianService: Birleşik birincil anahtar (VeterinarianId, ServiceId).
        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.ServiceId });

            entity.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianServices)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.Service)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // VeterinarianAvailability: Hekim silindiğinde çalışma saatleri de otomatik silinir.
        builder.Entity<VeterinarianAvailability>(entity =>
        {
            entity.HasIndex(va => new { va.VeterinarianId, va.DayOfWeek });

            entity.HasOne(va => va.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(va => va.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Pet: Sahip (ApplicationUser) ilişkisi Restrict olarak ayarlanır (çoklu kaskad yolu çakışmasını engeller).
        builder.Entity<Pet>(entity =>
        {
            entity.HasIndex(p => p.OwnerId);

            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // VaccineRecord: Evcil hayvan silindiğinde ona bağlı aşı kayıtları da silinir.
        builder.Entity<VaccineRecord>(entity =>
        {
            entity.HasIndex(vr => vr.PetId);

            entity.HasOne(vr => vr.Pet)
                .WithMany(p => p.VaccineRecords)
                .HasForeignKey(vr => vr.PetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Appointment: Tüm yabancı anahtarlarda Restrict kullanılarak kaskad silme çakışmaları tamamen önlenir.
        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.Price).HasPrecision(10, 2);

            entity.HasIndex(a => new { a.VeterinarianId, a.AppointmentDateTime });
            entity.HasIndex(a => a.OwnerId);

            entity.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Owner)
                .WithMany(u => u.Appointments)
                .HasForeignKey(a => a.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
