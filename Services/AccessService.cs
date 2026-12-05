using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Services;

// kullanicinin hangi verileri gorebilecegini tek yerde belirler
// MVC sayfalari, REST API ve MCP araclari bu servisi kullanir
public interface IAccessService
{
    string? GetUserId(ClaimsPrincipal user);

    // giris yapan uyenin hayvan sahibi kaydi
    Task<PetOwner?> GetOwnerAsync(ClaimsPrincipal user);

    // giris yapan veterinerin hekim kaydi
    Task<Veterinarian?> GetVeterinarianAsync(ClaimsPrincipal user);

    // kullanicinin gorebildigi hayvanlar
    IQueryable<Pet> VisiblePets(ClaimsPrincipal user);

    // kullanicinin gorebildigi randevular
    IQueryable<Appointment> VisibleAppointments(ClaimsPrincipal user);
}

public class AccessService : IAccessService
{
    private readonly AppDbContext _context;

    public AccessService(AppDbContext context)
    {
        _context = context;
    }

    // kullanicinin Identity numarasini aliyoruz
    public string? GetUserId(ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    public async Task<PetOwner?> GetOwnerAsync(ClaimsPrincipal user)
    {
        string? userId = GetUserId(user);

        if (userId == null)
        {
            return null;
        }

        return await _context.PetOwners
            .FirstOrDefaultAsync(o => o.UserId == userId);
    }

    public async Task<Veterinarian?> GetVeterinarianAsync(ClaimsPrincipal user)
    {
        string? userId = GetUserId(user);

        if (userId == null)
        {
            return null;
        }

        return await _context.Veterinarians
            .FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public IQueryable<Pet> VisiblePets(ClaimsPrincipal user)
    {
        IQueryable<Pet> pets = _context.Pets;

        // admin tum hayvanlari gorur
        if (user.IsInRole(RoleNames.Admin))
        {
            return pets;
        }

        string? userId = GetUserId(user);

        if (userId == null)
        {
            return pets.Where(p => false);
        }

        // veteriner sadece kendi randevusu olan hayvanlari gorur
        if (user.IsInRole(RoleNames.Veterinarian))
        {
            return pets.Where(p => _context.Appointments.Any(a =>
                a.PetId == p.Id &&
                a.Veterinarian.UserId == userId));
        }

        // uye disindaki roller icin hayvan bilgileri acilmaz
        if (!user.IsInRole(RoleNames.Member))
            return pets.Where(p => false);

        // uye sadece kendi hayvanlarini gorur
        return pets.Where(p =>
            p.PetOwner != null &&
            p.PetOwner.UserId == userId);
    }

    public IQueryable<Appointment> VisibleAppointments(ClaimsPrincipal user)
    {
        IQueryable<Appointment> appointments = _context.Appointments;

        // admin tum randevulari gorur
        if (user.IsInRole(RoleNames.Admin))
        {
            return appointments;
        }

        string? userId = GetUserId(user);

        if (userId == null)
        {
            return appointments.Where(a => false);
        }

        // veteriner sadece kendisine atanan randevulari gorur
        if (user.IsInRole(RoleNames.Veterinarian))
        {
            return appointments.Where(a => a.Veterinarian.UserId == userId);
        }

        // uye disindaki roller icin randevu bilgileri acilmaz
        if (!user.IsInRole(RoleNames.Member))
            return appointments.Where(a => false);

        // uye sadece kendi hayvanlarinin randevularini gorur
        return appointments.Where(a =>
            a.Pet.PetOwner != null &&
            a.Pet.PetOwner.UserId == userId);
    }
}
