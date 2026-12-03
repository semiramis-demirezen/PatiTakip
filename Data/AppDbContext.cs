using Microsoft.EntityFrameworkCore;
using PatiTakip.Models;

namespace PatiTakip.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Pet> Pets { get; set; }
    public DbSet<Service> Services { get; set; }
    public DbSet<Veterinarian> Veterinarians { get; set; }
    public DbSet<Vaccination> Vaccinations { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<VeterinarianWorkingHour> VeterinarianWorkingHours { get; set; }

    // klinikleri tutuyoruz
    public DbSet<Clinic> Clinics { get; set; }

    // veteriner hizmet eslestirmelerini tutuyoruz
    public DbSet<VeterinarianService> VeterinarianServices { get; set; }

    // hayvan sahiplerini veritabaninda tutuyoruz
    public DbSet<PetOwner> PetOwners { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // asi kaydini hayvanla iliskilendiriyoruz
        modelBuilder.Entity<Vaccination>()
            .HasOne(v => v.Pet)
            .WithMany()
            .HasForeignKey(v => v.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // randevunun hayvan iliskisi
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Pet)
            .WithMany()
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // randevunun veteriner iliskisi
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian)
            .WithMany()
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // randevunun hizmet iliskisi
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Service)
            .WithMany()
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // veterinerin calisma saatleri
        modelBuilder.Entity<VeterinarianWorkingHour>()
            .HasOne(w => w.Veterinarian)
            .WithMany()
            .HasForeignKey(w => w.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // veteriner hizmet iliskisi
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

        // ayni veteriner ve hizmet eslesmesi tekrarlanmamali
        modelBuilder.Entity<VeterinarianService>()
            .HasIndex(vs => new
            {
                vs.VeterinarianId,
                vs.ServiceId
            })
            .IsUnique();

        
        // evcil hayvani sahibiyle iliskilendiriyoruz
        modelBuilder.Entity<Pet>()
            .HasOne(p => p.PetOwner)
            .WithMany(o => o.Pets)
            .HasForeignKey(p => p.PetOwnerId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
