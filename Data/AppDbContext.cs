using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Models;
namespace PatiTakip.Data;

// kullanici ve rol tablolari icin IdentityDbContext kullaniyoruz
public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {

    }
    public DbSet<Pet> Pets {get; set; }

    // hizmet kayitlarini veritabaninda tutuyoruz
    public DbSet<Service> Services { get; set; }

    // veteriner hekim kayitlarini veritabaninda tutuyoruz
    public DbSet<Veterinarian> Veterinarians { get; set; }

    // asi kayitlarini veritabaninda tutuyoruz
    public DbSet<Vaccination> Vaccinations { get; set; }

    // randevu kayitlarini veritabaninda tutuyoruz
    public DbSet<Appointment> Appointments { get; set; }

    // veteriner calisma saatlerini veritabaninda tutuyoruz
    public DbSet<VeterinarianWorkingHour> VeterinarianWorkingHours { get; set; }

    // klinik bilgilerini veritabaninda tutuyoruz
    public DbSet<Clinic> Clinics { get; set; }

    // hayvan sahiplerini veritabaninda tutuyoruz
    public DbSet<PetOwner> PetOwners { get; set; }

    // veterinerlerin verebildigi hizmetleri veritabaninda tutuyoruz
    public DbSet<VeterinarianService> VeterinarianServices { get; set; }

    // muayene notlarini veritabaninda tutuyoruz
    public DbSet<MedicalRecord> MedicalRecords { get; set; }

    // veritabani iliskilerini tanimliyoruz
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity tablolari icin gerekli
        base.OnModelCreating(modelBuilder);

        // asi kaydini evcil hayvan ile iliskilendiriyoruz
        modelBuilder.Entity<Vaccination>()
            .HasOne(v => v.Pet)
            .WithMany()
            .HasForeignKey(v => v.PetId)
            .OnDelete(DeleteBehavior.Restrict);
        // randevuyu evcil hayvan ile iliskilendiriyoruz
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Pet)
            .WithMany()
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // randevuyu veteriner ile iliskilendiriyoruz
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian)
            .WithMany()
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // randevuyu hizmet ile iliskilendiriyoruz
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Service)
            .WithMany()
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);


        // calisma saatini ilgili veterinerle eslestiriyoruz
        modelBuilder.Entity<VeterinarianWorkingHour>()
            .HasOne(w => w.Veterinarian)
            .WithMany()
            .HasForeignKey(w => w.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // evcil hayvani sahibi ile iliskilendiriyoruz
        modelBuilder.Entity<Pet>()
            .HasOne(p => p.PetOwner)
            .WithMany(o => o.Pets)
            .HasForeignKey(p => p.PetOwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // veterinerin verebildigi hizmetleri eslestiriyoruz
        modelBuilder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Veterinarian)
            .WithMany()
            .HasForeignKey(vs => vs.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Service)
            .WithMany()
            .HasForeignKey(vs => vs.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // ayni veteriner ayni hizmetle iki kez eslestirilemez
        modelBuilder.Entity<VeterinarianService>()
            .HasIndex(vs => new { vs.VeterinarianId, vs.ServiceId })
            .IsUnique();

        // muayene notunu randevu ile eslestiriyoruz (her randevu icin tek not)
        modelBuilder.Entity<MedicalRecord>()
            .HasOne(m => m.Appointment)
            .WithMany()
            .HasForeignKey(m => m.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MedicalRecord>()
            .HasIndex(m => m.AppointmentId)
            .IsUnique();

        // kullanici numarasina gore hizli arama icin indeks ekliyoruz
        modelBuilder.Entity<PetOwner>()
            .HasIndex(o => o.UserId);

        modelBuilder.Entity<Veterinarian>()
            .HasIndex(v => v.UserId);
    }
}
