using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Controllers;

// klinik tanimlama islemleri (sadece admin)
[Authorize(Roles = RoleNames.Admin)]
public class ClinicsController : Controller
{
    // veritabani islemleri icin context kullaniyoruz
    private readonly AppDbContext _context;

    public ClinicsController(AppDbContext context)
    {
        _context = context;
    }

    // klinikleri listeliyoruz
    public async Task<IActionResult> Index()
    {
        List<Clinic> clinics = await _context.Clinics
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(clinics);
    }

    // klinik ekleme formunu aciyoruz
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // formdan gelen klinik bilgilerini kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Address,Phone,OpeningHours")] Clinic clinic)
    {
        if (!ModelState.IsValid)
        {
            return View(clinic);
        }

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Klinik başarıyla kaydedildi.";

        return RedirectToAction(nameof(Index));
    }

    // duzenlenecek klinigi getiriyoruz
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Clinic? clinic = await _context.Clinics.FindAsync(id);

        if (clinic == null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    // klinik bilgilerini guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Name,Address,Phone,OpeningHours")] Clinic model)
    {
        Clinic? clinic = await _context.Clinics.FindAsync(id);

        if (clinic == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;

            return View(model);
        }

        clinic.Name = model.Name;
        clinic.Address = model.Address;
        clinic.Phone = model.Phone;
        clinic.OpeningHours = model.OpeningHours;

        await _context.SaveChangesAsync();

        TempData["Message"] = "Klinik bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // silinecek klinigi getiriyoruz
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        Clinic? clinic = await _context.Clinics.FindAsync(id);

        if (clinic == null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    // onaylanan klinigi siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        Clinic? clinic = await _context.Clinics.FindAsync(id);

        if (clinic == null)
        {
            return NotFound();
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Klinik başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }
}
