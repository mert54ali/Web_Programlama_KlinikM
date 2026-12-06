using KlinikM.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KlinikM.Data;

/// <summary>
/// Uygulama başlatıldığında veritabanı migration'larını uygular ve veritabanı boşsa
/// temel roller, kullanıcılar, klinik bilgisi, hizmetler, veteriner hekimler ve örnek kayıtları ekler.
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// Yönetici (Admin) hesabının e-posta adresi. Sunum öncesi tek yerden kolayca güncellenebilir.
    /// </summary>
    public const string AdminEmail = "ogrencinumarasi@sakarya.edu.tr";

    private const string DefaultSeedPassword = "sau";

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Bekleyen tüm EF Core migration'larını uygula (veritabanı yoksa oluşturur).
        await context.Database.MigrateAsync();

        // 1. Roller: Admin, Veteriner, Uye
        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                EnsureSucceeded(roleResult, $"'{roleName}' rolü oluşturulurken hata oluştu");
            }
        }

        // 2. Admin Kullanıcısı
        await EnsureUserWithRoleAsync(
            userManager,
            email: AdminEmail,
            password: DefaultSeedPassword,
            fullName: "Sistem Yöneticisi",
            role: RoleNames.Admin);

        // 3. Klinik Bilgisi
        if (!await context.ClinicInfos.AnyAsync())
        {
            context.ClinicInfos.Add(new ClinicInfo
            {
                Name = "Klinik M",
                Address = "Kemalpaşa Mah. Üniversite Cad. No:42, Serdivan / Sakarya",
                Phone = "0264 211 45 60",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(18, 0)
            });

            await context.SaveChangesAsync();
        }

        // 4. Örnek Hizmetler (5 adet)
        if (!await context.Services.AnyAsync())
        {
            var defaultServices = new List<Service>
            {
                new()
                {
                    Name = "Genel Muayene",
                    Description = "Kapsamlı fiziksel muayene, ateş, kalp ve solunum değerlendirmesi ile genel sağlık kontrolü.",
                    DurationMinutes = 30,
                    Price = 600m,
                    IsActive = true
                },
                new()
                {
                    Name = "Karma Aşı",
                    Description = "Evcil dostunuzu yaygın viral hastalıklara karşı koruyan koruyucu karma aşı uygulaması.",
                    DurationMinutes = 20,
                    Price = 450m,
                    IsActive = true
                },
                new()
                {
                    Name = "Diş Temizliği",
                    Description = "Ultrasonik cihazla diş taşı temizliği, ağız sağlığı taraması ve diş eti bakımı.",
                    DurationMinutes = 45,
                    Price = 1200m,
                    IsActive = true
                },
                new()
                {
                    Name = "Kısırlaştırma",
                    Description = "Steril ameliyathane ortamında güvenli anestezi ve operasyon sonrası takip ile kısırlaştırma.",
                    DurationMinutes = 60,
                    Price = 2500m,
                    IsActive = true
                },
                new()
                {
                    Name = "Tıraş ve Bakım",
                    Description = "Hijyenik tüy kesimi, tırnak bakımı, kulak temizliği ve dermatolojik banyo uygulaması.",
                    DurationMinutes = 40,
                    Price = 700m,
                    IsActive = true
                }
            };

            context.Services.AddRange(defaultServices);
            await context.SaveChangesAsync();
        }

        // 5. Örnek Veteriner Hekimler (2 adet) + Hizmet Atamaları + Müsaitlikler
        var vet1User = await EnsureUserWithRoleAsync(
            userManager,
            email: "vet1@klinikm.com",
            password: DefaultSeedPassword,
            fullName: "Ayşe Yılmaz",
            role: RoleNames.Veteriner);

        var vet2User = await EnsureUserWithRoleAsync(
            userManager,
            email: "vet2@klinikm.com",
            password: DefaultSeedPassword,
            fullName: "Mehmet Demir",
            role: RoleNames.Veteriner);

        if (!await context.Veterinarians.AnyAsync())
        {
            var allServices = await context.Services.ToListAsync();
            var servicesByName = allServices.ToDictionary(s => s.Name);

            var vet1 = new Veterinarian
            {
                UserId = vet1User.Id,
                FullName = "Ayşe Yılmaz",
                Title = "Uzm. Vet. Hek.",
                Specialties = "Dahiliye, Koruyucu Hekimlik, Ağız ve Diş Sağlığı, Bakım",
                IsActive = true
            };

            var vet2 = new Veterinarian
            {
                UserId = vet2User.Id,
                FullName = "Mehmet Demir",
                Title = "Vet. Hek.",
                Specialties = "Cerrahi, Kısırlaştırma, Genel Muayene, Aşı Takibi",
                IsActive = true
            };

            context.Veterinarians.AddRange(vet1, vet2);
            await context.SaveChangesAsync();

            // Hizmet atamaları (her 5 hizmet en az bir hekimde tanımlı olacak şekilde)
            var vet1ServiceNames = new[] { "Genel Muayene", "Karma Aşı", "Diş Temizliği", "Tıraş ve Bakım" };
            var vet2ServiceNames = new[] { "Genel Muayene", "Karma Aşı", "Diş Temizliği", "Kısırlaştırma" };

            foreach (var name in vet1ServiceNames)
            {
                if (servicesByName.TryGetValue(name, out var service))
                {
                    context.VeterinarianServices.Add(new VeterinarianService
                    {
                        VeterinarianId = vet1.Id,
                        ServiceId = service.Id
                    });
                }
            }

            foreach (var name in vet2ServiceNames)
            {
                if (servicesByName.TryGetValue(name, out var service))
                {
                    context.VeterinarianServices.Add(new VeterinarianService
                    {
                        VeterinarianId = vet2.Id,
                        ServiceId = service.Id
                    });
                }
            }

            // Pazartesi - Cumartesi 09:00 - 17:00 müsaitlik kayıtları
            var workingDays = new[]
            {
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday,
                DayOfWeek.Saturday
            };

            foreach (var vet in new[] { vet1, vet2 })
            {
                foreach (var day in workingDays)
                {
                    context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet.Id,
                        DayOfWeek = day,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(17, 0)
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        // 6. Örnek Üye, Evcil Hayvan ("Pamuk") ve 2 Aşı Kaydı (biri geçmiş, biri yaklaşan)
        var memberUser = await EnsureUserWithRoleAsync(
            userManager,
            email: "uye@klinikm.com",
            password: DefaultSeedPassword,
            fullName: "Zeynep Kaya",
            role: RoleNames.Uye);

        if (!await context.Pets.AnyAsync())
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            var pamuk = new Pet
            {
                OwnerId = memberUser.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "British Shorthair",
                BirthDate = today.AddYears(-2).AddMonths(-4),
                WeightKg = 4.2,
                PhotoPath = null,
                VaccineRecords = new List<VaccineRecord>
                {
                    new()
                    {
                        VaccineName = "Kuduz Aşısı",
                        AdministeredDate = today.AddMonths(-14),
                        NextDueDate = today.AddMonths(-2),
                        Notes = "Yıllık kuduz aşısı uygulandı; tekrar tarihi geçtiği için yenilenmesi önerilir."
                    },
                    new()
                    {
                        VaccineName = "Karma Aşı (FVRCP)",
                        AdministeredDate = today.AddMonths(-11).AddDays(-15),
                        NextDueDate = today.AddDays(15),
                        Notes = "İlk doz sorunsuz tamamlandı; yıllık rapel randevusu yaklaşıyor."
                    }
                }
            };

            context.Pets.Add(pamuk);
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserWithRoleAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                McpApiKey = ApplicationUser.GenerateMcpApiKey()
            };

            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, $"'{email}' kullanıcısı oluşturulurken hata oluştu");
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            EnsureSucceeded(roleResult, $"'{email}' kullanıcısına '{role}' rolü atanırken hata oluştu");
        }

        return user;
    }

    private static void EnsureSucceeded(IdentityResult result, string contextMessage)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            throw new InvalidOperationException($"{contextMessage}: {errors}");
        }
    }
}
