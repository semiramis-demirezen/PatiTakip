using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Models;

namespace PatiTakip.Data;

// uygulama ilk acildiginda roller, admin hesabi ve ornek veriler olusturulur
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        AppDbContext context = services.GetRequiredService<AppDbContext>();

        // migration islemleri kurulumda yedek alindiktan sonra bilincli olarak yapilir
        // uygulama acilirken mevcut veritabani sessizce degistirilmez
        int identityTables = await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sqlite_master WHERE type='table' AND name IN ('AspNetUsers','AspNetRoles')")
            .SingleAsync();
        if (identityTables != 2)
        {
            Console.WriteLine("PatiTakip: Identity tablolari eksik. scripts/kurulum.sh ile migration uygulayin.");
            return;
        }

        await SeedRolesAndAdminAsync(services, configuration);
        if (configuration.GetValue<bool>("PatiTakip:SeedDemoData"))
            await SeedSampleDataAsync(context);
    }

    // Admin, Veteriner ve Uye rollerini ve admin hesabini olusturuyoruz
    private static async Task SeedRolesAndAdminAsync(IServiceProvider services, IConfiguration configuration)
    {
        RoleManager<IdentityRole> roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        UserManager<IdentityUser> userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        string[] roles = { RoleNames.Admin, RoleNames.Veterinarian, RoleNames.Member };

        foreach (string role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // admin kullanici bilgileri yalnizca ortam degiskenleri veya user secrets ile verilir
        string? adminEmail = configuration["SeedAdmin:Email"];
        string? adminPassword = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            Console.WriteLine("PatiTakip: Admin olusturmak icin SeedAdmin__Email ve SeedAdmin__Password ayarlayin.");
            return;
        }

        IdentityUser? admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            // odevde istenen kisa admin sifresi uye sifre kuralina takilmasin diye
            // sifreyi dogrudan hash'leyip kaydediyoruz
            admin.PasswordHash = userManager.PasswordHasher.HashPassword(admin, adminPassword);

            await userManager.CreateAsync(admin);
        }

        if (!await userManager.IsInRoleAsync(admin, RoleNames.Admin))
        {
            await userManager.AddToRoleAsync(admin, RoleNames.Admin);
        }
    }

    // sunum ve test icin bos tablolara ornek veriler ekliyoruz
    private static async Task SeedSampleDataAsync(AppDbContext context)
    {
        if (!await context.Clinics.AnyAsync())
        {
            context.Clinics.Add(new Clinic
            {
                Name = "PatiTakip Veteriner Kliniği",
                Address = "Serdivan, Sakarya",
                Phone = "0264 000 00 00",
                OpeningHours = "Pzt-Cuma 09:00-17:00"
            });
        }

        if (!await context.Services.AnyAsync())
        {
            context.Services.AddRange(
                new Service { Name = "Muayene", DurationMinutes = 30, Price = 500 },
                new Service { Name = "Aşı", DurationMinutes = 15, Price = 300 },
                new Service { Name = "Kısırlaştırma", DurationMinutes = 90, Price = 2500 },
                new Service { Name = "Diş Temizliği", DurationMinutes = 45, Price = 900 },
                new Service { Name = "Tıraş ve Bakım", DurationMinutes = 60, Price = 700 });
        }

        if (!await context.Veterinarians.AnyAsync())
        {
            context.Veterinarians.AddRange(
                new Veterinarian { FullName = "Dr. Elif Kaya", Specialty = "Küçük Hayvan" },
                new Veterinarian { FullName = "Dr. Mert Aydın", Specialty = "Cerrahi" });
        }

        await context.SaveChangesAsync();

        // calisma saati yoksa tum veterinerlere hafta ici mesai ekliyoruz
        if (!await context.VeterinarianWorkingHours.AnyAsync())
        {
            List<Veterinarian> veterinarians = await context.Veterinarians.ToListAsync();

            foreach (Veterinarian veterinarian in veterinarians)
            {
                for (int day = 1; day <= 5; day++)
                {
                    context.VeterinarianWorkingHours.Add(new VeterinarianWorkingHour
                    {
                        VeterinarianId = veterinarian.Id,
                        WeekDay = day,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(12, 0)
                    });

                    context.VeterinarianWorkingHours.Add(new VeterinarianWorkingHour
                    {
                        VeterinarianId = veterinarian.Id,
                        WeekDay = day,
                        StartTime = new TimeOnly(13, 0),
                        EndTime = new TimeOnly(17, 0)
                    });
                }
            }
        }

        // hizmet eslestirmesi yoksa her veterinere tum hizmetleri veriyoruz
        if (!await context.VeterinarianServices.AnyAsync())
        {
            List<Veterinarian> veterinarians = await context.Veterinarians.ToListAsync();
            List<Service> services = await context.Services.ToListAsync();

            foreach (Veterinarian veterinarian in veterinarians)
            {
                foreach (Service service in services)
                {
                    context.VeterinarianServices.Add(new VeterinarianService
                    {
                        VeterinarianId = veterinarian.Id,
                        ServiceId = service.Id
                    });
                }
            }
        }

        await context.SaveChangesAsync();
    }
}
