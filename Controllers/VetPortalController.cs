using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Controllers;

// veterinerin kendi randevularini yonettigi sayfalar
// veteriner sadece kendisine atanan randevulari gorur ve isler
[Authorize(Roles = RoleNames.Veterinarian)]
public class VetPortalController : Controller
{
    private readonly AppDbContext _context;
    private readonly IAccessService _accessService;
    private readonly IAppointmentService _appointmentService;

    public VetPortalController(
        AppDbContext context,
        IAccessService accessService,
        IAppointmentService appointmentService)
    {
        _context = context;
        _accessService = accessService;
        _appointmentService = appointmentService;
    }

    // veterinere atanan randevulari listeliyoruz
    public async Task<IActionResult> Index()
    {
        List<Appointment> appointments = await _accessService.VisibleAppointments(User)
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    // veteriner sadece kendisine atanmis hastalarin asi bilgilerini gorebilir
    [HttpGet]
    public async Task<IActionResult> Vaccinations()
    {
        IQueryable<int> visibleIds = _accessService.VisiblePets(User).Select(p => p.Id);
        List<Vaccination> vaccinations = await _context.Vaccinations
            .Include(v => v.Pet)
            .Where(v => visibleIds.Contains(v.PetId))
            .OrderByDescending(v => v.DateAdministered)
            .ToListAsync();
        return View(vaccinations);
    }

    // randevuyu onayliyoruz, reddediyoruz veya tamamliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, string status)
    {
        // baska veterinerin randevusuna dokunulamaz
        bool isMine = await _accessService.VisibleAppointments(User).AnyAsync(a => a.Id == id);

        if (!isMine)
        {
            return NotFound();
        }

        BookingResult result = await _appointmentService.ChangeStatusAsync(id, status ?? string.Empty);

        if (result.Success)
        {
            TempData["Message"] = status == AppointmentStatus.Approved
                ? "Randevu onaylandı."
                : status == AppointmentStatus.Rejected
                    ? "Randevu reddedildi."
                    : "Randevu tamamlandı.";
        }
        else
        {
            TempData["Message"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    // muayene notu formunu aciyoruz
    [HttpGet]
    public async Task<IActionResult> Note(int id)
    {
        Appointment? appointment = await FindMyAppointmentAsync(id);

        if (appointment == null)
        {
            return NotFound();
        }

        if (appointment.Status != AppointmentStatus.Completed)
        {
            TempData["Message"] = "Muayene notu sadece tamamlanan randevular için girilebilir.";

            return RedirectToAction(nameof(Index));
        }

        MedicalRecord? record = await _context.MedicalRecords
            .FirstOrDefaultAsync(m => m.AppointmentId == id);

        ViewBag.PetName = appointment.Pet.Name;

        return View(record ?? new MedicalRecord { AppointmentId = id });
    }

    // muayene notunu kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Note(int id, string? notes)
    {
        Appointment? appointment = await FindMyAppointmentAsync(id);

        if (appointment == null)
        {
            return NotFound();
        }

        if (appointment.Status != AppointmentStatus.Completed)
        {
            TempData["Message"] = "Muayene notu sadece tamamlanan randevular için girilebilir.";

            return RedirectToAction(nameof(Index));
        }

        MedicalRecord? record = await _context.MedicalRecords
            .FirstOrDefaultAsync(m => m.AppointmentId == id);

        // not bos olamaz ve 2000 karakteri gecemez
        if (string.IsNullOrWhiteSpace(notes))
        {
            ModelState.AddModelError(string.Empty, "Muayene notu zorunludur.");
        }
        else if (notes.Length > 2000)
        {
            ModelState.AddModelError(string.Empty, "Muayene notu en fazla 2000 karakter olabilir.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.PetName = appointment.Pet.Name;

            return View(new MedicalRecord { AppointmentId = id, Notes = notes ?? string.Empty });
        }

        if (record == null)
        {
            record = new MedicalRecord
            {
                AppointmentId = id,
                Notes = notes!.Trim(),
                CreatedAt = _appointmentService.GetTurkeyNow()
            };

            _context.MedicalRecords.Add(record);
        }
        else
        {
            record.Notes = notes!.Trim();
        }

        await _context.SaveChangesAsync();

        TempData["Message"] = "Muayene notu kaydedildi.";

        return RedirectToAction(nameof(Index));
    }

    // sadece giris yapan veterinerin kendi randevusunu buluyoruz
    private async Task<Appointment?> FindMyAppointmentAsync(int id)
    {
        return await _accessService.VisibleAppointments(User)
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);
    }
}
