using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Services;

public class ClinicService : IClinicService
{
    private readonly AppDbContext _context;

    public ClinicService(AppDbContext context)
    {
        _context = context;
    }

    // klinikleri listeliyoruz
    public List<Clinic> GetAll()
    {
        return _context.Clinics
            .OrderBy(c => c.Name)
            .ToList();
    }

    // numarasina gore klinigi buluyoruz
    public Clinic? GetById(int id)
    {
        return _context.Clinics.Find(id);
    }

    // yeni klinik ekliyoruz
    public void Add(Clinic clinic)
    {
        _context.Clinics.Add(clinic);
        _context.SaveChanges();
    }

    // klinik bilgilerini guncelliyoruz
    public bool Update(int id, Clinic updatedClinic)
    {
        Clinic? clinic = _context.Clinics.Find(id);

        if (clinic == null)
        {
            return false;
        }

        clinic.Name = updatedClinic.Name;
        clinic.Address = updatedClinic.Address;
        clinic.Phone = updatedClinic.Phone;

        _context.SaveChanges();
        return true;
    }

    // klinigi siliyoruz
    public bool Delete(int id)
    {
        Clinic? clinic = _context.Clinics.Find(id);

        if (clinic == null)
        {
            return false;
        }

        _context.Clinics.Remove(clinic);
        _context.SaveChanges();

        return true;
    }
}
