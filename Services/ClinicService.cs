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
}
