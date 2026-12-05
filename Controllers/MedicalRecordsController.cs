using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Controllers;

// muayene notlarini admin icin listeler
[Authorize(Roles = RoleNames.Admin)]
public class MedicalRecordsController : Controller
{
    private readonly AppDbContext _context;

    public MedicalRecordsController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        List<MedicalRecord> records = await _context.MedicalRecords
            .Include(m => m.Appointment)
                .ThenInclude(a => a.Pet)
            .Include(m => m.Appointment)
                .ThenInclude(a => a.Veterinarian)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        return View(records);
    }
}
