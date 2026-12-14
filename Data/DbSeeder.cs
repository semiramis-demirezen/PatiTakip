using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Models;

namespace PatiTakip.Data;

// uygulama ilk acildiginda gerekli kayitlari olusturuyoruz
public static class DbSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var context = services.GetRequiredService<AppDbContext>();

        var environment =
            services.GetRequiredService<IWebHostEnvironment>();

        // identity tablolarinin varligini kontrol ediyoruz
        int identityTables = await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sqlite_master " +
            "WHERE type='table' AND name IN ('AspNetUsers','AspNetRoles')")
            .SingleAsync();

        if (identityTables != 2)
        {
            Console.WriteLine("Veritabani tablolari eksik.");
            return;
        }

        await SeedRolesAndAdminAsync(services, configuration);

        // ornek verileri gelistirme ortaminda olusturuyoruz
        if (environment.IsDevelopment() &&
            configuration.GetValue<bool>("PatiTakip:SeedDemoData"))
        {
            await SeedSampleDataAsync(context);
            await SeedDemoAccountsAsync(services, context, configuration);
        }
    }

    // roller ve yonetici hesabi
    private static async Task SeedRolesAndAdminAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var roleManager =
            services.GetRequiredService<RoleManager<IdentityRole>>();

        var userManager =
            services.GetRequiredService<UserManager<IdentityUser>>();

        string[] roles =
        {
            RoleNames.Admin,
            RoleNames.Veterinarian,
            RoleNames.Member
        };

        foreach (string role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                CheckResult(
                    await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }

        string? adminEmail = configuration["SeedAdmin:Email"];
        string? adminPassword = configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            // odevde istenen yonetici sifresini hashliyoruz
            admin.PasswordHash =
                userManager.PasswordHasher.HashPassword(
                    admin, adminPassword);

            CheckResult(await userManager.CreateAsync(admin));
        }

        if (!await userManager.IsInRoleAsync(admin, RoleNames.Admin))
        {
            CheckResult(await userManager.AddToRoleAsync(
                admin, RoleNames.Admin));
        }
    }

    // klinik hizmet ve veteriner kayitlari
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
                new Service
                {
                    Name = "Muayene",
                    DurationMinutes = 30,
                    Price = 500
                },
                new Service
                {
                    Name = "Aşı",
                    DurationMinutes = 15,
                    Price = 300
                },
                new Service
                {
                    Name = "Kısırlaştırma",
                    DurationMinutes = 90,
                    Price = 2500
                },
                new Service
                {
                    Name = "Diş Temizliği",
                    DurationMinutes = 45,
                    Price = 900
                },
                new Service
                {
                    Name = "Tıraş ve Bakım",
                    DurationMinutes = 60,
                    Price = 700
                }
            );
        }

        if (!await context.Veterinarians.AnyAsync())
        {
            context.Veterinarians.AddRange(
                new Veterinarian
                {
                    FullName = "Dr. Semiramis Demirezen",
                    Specialty = "Küçük Hayvan"
                },
                new Veterinarian
                {
                    FullName = "Dr. Vahide Erdoğan",
                    Specialty = "Cerrahi"
                }
            );
        }

        await context.SaveChangesAsync();

        var veterinarians = await context.Veterinarians.ToListAsync();
        var services = await context.Services.ToListAsync();

        // veterinerlerin hafta ici calisma saatlerini ekliyoruz
        if (!await context.VeterinarianWorkingHours.AnyAsync())
        {
            foreach (var veterinarian in veterinarians)
            {
                for (int day = 1; day <= 5; day++)
                {
                    context.VeterinarianWorkingHours.AddRange(
                        new VeterinarianWorkingHour
                        {
                            VeterinarianId = veterinarian.Id,
                            WeekDay = day,
                            StartTime = new TimeOnly(9, 0),
                            EndTime = new TimeOnly(12, 0)
                        },
                        new VeterinarianWorkingHour
                        {
                            VeterinarianId = veterinarian.Id,
                            WeekDay = day,
                            StartTime = new TimeOnly(13, 0),
                            EndTime = new TimeOnly(17, 0)
                        }
                    );
                }
            }
        }

        // veterinerleri hizmetlerle eslestiriyoruz
        if (!await context.VeterinarianServices.AnyAsync())
        {
            foreach (var veterinarian in veterinarians)
            {
                foreach (var service in services)
                {
                    context.VeterinarianServices.Add(
                        new VeterinarianService
                        {
                            VeterinarianId = veterinarian.Id,
                            ServiceId = service.Id
                        });
                }
            }
        }

        await context.SaveChangesAsync();
    }

    // ornek kullanicilari ve kayitlari olusturuyoruz
    private static async Task SeedDemoAccountsAsync(
        IServiceProvider services,
        AppDbContext context,
        IConfiguration configuration)
    {
        var userManager =
            services.GetRequiredService<UserManager<IdentityUser>>();

        string? password = configuration["DemoAccounts:Password"];

        if (string.IsNullOrWhiteSpace(password))
            return;

        // ayni hesaplarin tekrar olusturulmasini engelliyoruz
        string[] emails =
        {
            "veteriner@gmail.com",
            "veteriner2@gmail.com",
            "uye@gmail.com",
            "uye2@gmail.com"
        };

        int existingCount = 0;

        foreach (string email in emails)
        {
            if (await userManager.FindByEmailAsync(email) != null)
                existingCount++;
        }

        if (existingCount == emails.Length)
            return;

        if (existingCount > 0)
        {
            Console.WriteLine("Ornek hesaplarin bir kismi zaten mevcut.");
            return;
        }

        // veterinerleri buluyoruz
        var semiramis = await context.Veterinarians
            .FirstOrDefaultAsync(v =>
                v.FullName == "Dr. Semiramis Demirezen"
                && v.UserId == null);

        var vahide = await context.Veterinarians
            .FirstOrDefaultAsync(v =>
                v.FullName == "Dr. Vahide Erdoğan"
                && v.UserId == null);

        if (semiramis == null || vahide == null)
            return;

        // hizmetleri getiriyoruz
        var examination = await context.Services
            .FirstAsync(s => s.Name == "Muayene");

        var vaccine = await context.Services
            .FirstAsync(s => s.Name == "Aşı");

        var dental = await context.Services
            .FirstAsync(s => s.Name == "Diş Temizliği");

        var grooming = await context.Services
            .FirstAsync(s => s.Name == "Tıraş ve Bakım");

        await using var transaction =
            await context.Database.BeginTransactionAsync();

        // veteriner hesaplarini olusturuyoruz
        var vet1 = await CreateDemoUserAsync(
            userManager,
            "veteriner@gmail.com",
            password,
            RoleNames.Veterinarian);

        var vet2 = await CreateDemoUserAsync(
            userManager,
            "veteriner2@gmail.com",
            password,
            RoleNames.Veterinarian);

        semiramis.UserId = vet1.Id;
        vahide.UserId = vet2.Id;

        // uye hesaplarini olusturuyoruz
        var member1 = await CreateDemoUserAsync(
            userManager,
            "uye@gmail.com",
            password,
            RoleNames.Member);

        var member2 = await CreateDemoUserAsync(
            userManager,
            "uye2@gmail.com",
            password,
            RoleNames.Member);

        // hayvan sahiplerini ekliyoruz
        var nurbaki = new PetOwner
        {
            FullName = "Nurbaki Demirezen",
            Phone = "05000000001",
            Email = member1.Email,
            UserId = member1.Id
        };

        var nurullah = new PetOwner
        {
            FullName = "Nurullah Demirezen",
            Phone = "05000000002",
            Email = member2.Email,
            UserId = member2.Id
        };

        context.PetOwners.AddRange(nurbaki, nurullah);

        await context.SaveChangesAsync();

        // nurbakinin evcil hayvanlari
        var pamuk = new Pet
        {
            Name = "Pamuk",
            Species = "Kedi",
            Breed = "British Shorthair",
            BirthDate = new DateTime(2023, 5, 14),
            Weight = 4.2,
            PetOwnerId = nurbaki.Id
        };

        var karabas = new Pet
        {
            Name = "Karabaş",
            Species = "Köpek",
            Breed = "Golden Retriever",
            BirthDate = new DateTime(2022, 8, 20),
            Weight = 28.5,
            PetOwnerId = nurbaki.Id
        };

        // nurullahin evcil hayvanlari
        var findik = new Pet
        {
            Name = "Fındık",
            Species = "Kedi",
            Breed = "Tekir",
            BirthDate = new DateTime(2024, 3, 10),
            Weight = 3.6,
            PetOwnerId = nurullah.Id
        };

        var kopuk = new Pet
        {
            Name = "Köpük",
            Species = "Köpek",
            Breed = "Pomeranian",
            BirthDate = new DateTime(2023, 1, 18),
            Weight = 3.2,
            PetOwnerId = nurullah.Id
        };

        var minnos = new Pet
        {
            Name = "Minnoş",
            Species = "Kedi",
            Breed = "Ankara Kedisi",
            BirthDate = new DateTime(2021, 9, 25),
            Weight = 4.8,
            PetOwnerId = nurullah.Id
        };

        context.Pets.AddRange(
            pamuk,
            karabas,
            findik,
            kopuk,
            minnos);

        await context.SaveChangesAsync();

        // turkiye tarihini aliyoruz
        DateTime today = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul")).Date;

        DateTime day = today.AddDays(10);

        // randevulari hafta icine denk getiriyoruz
        while (day.DayOfWeek == DayOfWeek.Saturday ||
            day.DayOfWeek == DayOfWeek.Sunday ||
            await context.Appointments.AnyAsync(a =>
                (a.VeterinarianId == semiramis.Id ||
                    a.VeterinarianId == vahide.Id) &&
                a.AppointmentDate >= day &&
                a.AppointmentDate < day.AddDays(1)))
        {
            day = day.AddDays(1);
        }

        // gecmis tarihli ornek randevular icin uygun gunu buluyoruz
        DateTime pastDay = today.AddDays(-1);

        while (pastDay.DayOfWeek == DayOfWeek.Saturday ||
            pastDay.DayOfWeek == DayOfWeek.Sunday)
        {
            pastDay = pastDay.AddDays(-1);
        }

        // randevulari olusturuyoruz
        context.Appointments.AddRange(
            new Appointment
            {
                PetId = pamuk.Id,
                VeterinarianId = semiramis.Id,
                ServiceId = examination.Id,
                AppointmentDate = day.AddHours(9),
                Status = "Bekliyor",
                CreatedByName = nurbaki.FullName
            },
            new Appointment
            {
                PetId = karabas.Id,
                VeterinarianId = vahide.Id,
                ServiceId = vaccine.Id,
                AppointmentDate = day.AddHours(10),
                Status = "Bekliyor",
                CreatedByName = nurbaki.FullName
            },
            new Appointment
            {
                PetId = findik.Id,
                VeterinarianId = semiramis.Id,
                ServiceId = dental.Id,
                AppointmentDate = day.AddHours(11),
                Status = "Onaylandı",
                CreatedByName = nurullah.FullName
            },
            new Appointment
            {
                PetId = kopuk.Id,
                VeterinarianId = vahide.Id,
                ServiceId = grooming.Id,
                AppointmentDate = pastDay.AddHours(13),
                Status = "Onaylandı",
                CreatedByName = nurullah.FullName
            },
            new Appointment
            {
                PetId = minnos.Id,
                VeterinarianId = semiramis.Id,
                ServiceId = examination.Id,
                AppointmentDate = pastDay.AddHours(15),
                Status = "Bekliyor",
                CreatedByName = nurullah.FullName
            }
        );

        // ornek asi kayitlarini olusturuyoruz
        context.Vaccinations.AddRange(
            new Vaccination
            {
                PetId = pamuk.Id,
                VaccineName = "Karma Aşı",
                DateAdministered = today.AddMonths(-6),
                NextDoseDate = today.AddMonths(6)
            },
            new Vaccination
            {
                PetId = karabas.Id,
                VaccineName = "Kuduz Aşısı",
                DateAdministered = today.AddMonths(-11),
                NextDoseDate = today.AddDays(7)
            },
            new Vaccination
            {
                PetId = findik.Id,
                VaccineName = "Karma Aşı",
                DateAdministered = today.AddMonths(-3),
                NextDoseDate = today.AddMonths(9)
            },
            new Vaccination
            {
                PetId = kopuk.Id,
                VaccineName = "Kuduz Aşısı",
                DateAdministered = today.AddMonths(-8),
                NextDoseDate = today.AddMonths(4)
            },
            new Vaccination
            {
                PetId = minnos.Id,
                VaccineName = "Lösemi Aşısı",
                DateAdministered = today.AddMonths(-10),
                NextDoseDate = today.AddMonths(2)
            }
        );

        await context.SaveChangesAsync();

        await transaction.CommitAsync();

        Console.WriteLine("Ornek kayitlar basariyla olusturuldu.");
    }

    // tekrar eden kullanici olusturma islemlerini burada topluyoruz
    private static async Task<IdentityUser> CreateDemoUserAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = new IdentityUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        CheckResult(await userManager.CreateAsync(user, password));

        CheckResult(await userManager.AddToRoleAsync(user, role));

        return user;
    }

    // kullanici islemlerinde hata olup olmadigini kontrol ediyoruz
    private static void CheckResult(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join(", ",
                    result.Errors.Select(e => e.Description)));
        }
    }
}