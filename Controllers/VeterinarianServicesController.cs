using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.ViewModels;

namespace PatiTakip.Controllers;

// hangi veterinerin hangi hizmeti verdigini yonetir (sadece admin)
[Authorize(Roles = RoleNames.Admin)]
public class VeterinarianServicesController : Controller
{
    private readonly AppDbContext _context;

    public VeterinarianServicesController(AppDbContext context)
    {
        _context = context;
    }

    // eslestirmeleri listeliyoruz
    public async Task<IActionResult> Index()
    {
        List<VeterinarianService> records = await _context.VeterinarianServices
            .Include(vs => vs.Veterinarian)
            .Include(vs => vs.Service)
            .OrderBy(vs => vs.Veterinarian.FullName)
            .ThenBy(vs => vs.Service.Name)
            .ToListAsync();

        return View(records);
    }

    // eslestirme formunu aciyoruz
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadOptionsAsync();

        return View(new VeterinarianServiceCreateViewModel());
    }

    // yeni eslestirmeyi kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianServiceCreateViewModel model)
    {
        await LoadOptionsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool veterinarianExists = await _context.Veterinarians.AnyAsync(v => v.Id == model.VeterinarianId!.Value);
        bool serviceExists = await _context.Services.AnyAsync(s => s.Id == model.ServiceId!.Value);

        if (!veterinarianExists)
        {
            ModelState.AddModelError(nameof(model.VeterinarianId), "Seçilen veteriner hekim bulunamadı.");
        }

        if (!serviceExists)
        {
            ModelState.AddModelError(nameof(model.ServiceId), "Seçilen hizmet bulunamadı.");
        }

        // ayni eslestirme ikinci kez eklenemez
        bool alreadyExists = await _context.VeterinarianServices.AnyAsync(vs =>
            vs.VeterinarianId == model.VeterinarianId!.Value &&
            vs.ServiceId == model.ServiceId!.Value);

        if (alreadyExists)
        {
            ModelState.AddModelError(string.Empty, "Bu veteriner hekim bu hizmetle zaten eşleştirilmiş.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.VeterinarianServices.Add(new VeterinarianService
        {
            VeterinarianId = model.VeterinarianId!.Value,
            ServiceId = model.ServiceId!.Value
        });

        await _context.SaveChangesAsync();

        TempData["Message"] = "Eşleştirme başarıyla kaydedildi.";

        return RedirectToAction(nameof(Index));
    }

    // eslestirmeyi guncelliyoruz
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _context.VeterinarianServices.FindAsync(id);
        if (record == null) return NotFound();
        await LoadOptionsAsync();
        ViewBag.EditId = id;
        return View(new VeterinarianServiceCreateViewModel
        {
            VeterinarianId = record.VeterinarianId,
            ServiceId = record.ServiceId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianServiceCreateViewModel model)
    {
        var record = await _context.VeterinarianServices.FindAsync(id);
        if (record == null) return NotFound();
        await LoadOptionsAsync();
        ViewBag.EditId = id;
        if (!ModelState.IsValid) return View(model);

        if (!await _context.Veterinarians.AnyAsync(v => v.Id == model.VeterinarianId!.Value))
            ModelState.AddModelError(nameof(model.VeterinarianId), "Veteriner bulunamadı.");
        if (!await _context.Services.AnyAsync(x => x.Id == model.ServiceId!.Value))
            ModelState.AddModelError(nameof(model.ServiceId), "Hizmet bulunamadı.");
        if (await _context.VeterinarianServices.AnyAsync(x => x.Id != id &&
                x.VeterinarianId == model.VeterinarianId!.Value && x.ServiceId == model.ServiceId!.Value))
            ModelState.AddModelError(string.Empty, "Bu eşleştirme zaten mevcut.");
        if (!ModelState.IsValid) return View(model);

        record.VeterinarianId = model.VeterinarianId!.Value;
        record.ServiceId = model.ServiceId!.Value;
        await _context.SaveChangesAsync();
        TempData["Message"] = "Eşleştirme güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // silmeden once onay sayfasini gosteriyoruz
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _context.VeterinarianServices
            .Include(x => x.Veterinarian).Include(x => x.Service)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (record == null) return NotFound();
        return View(record);
    }

    // eslestirmeyi kaldiriyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        VeterinarianService? record = await _context.VeterinarianServices.FindAsync(id);

        if (record == null)
        {
            return NotFound();
        }

        _context.VeterinarianServices.Remove(record);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Eşleştirme kaldırıldı.";

        return RedirectToAction(nameof(Index));
    }

    // veteriner ve hizmet listelerini hazirliyoruz
    private async Task LoadOptionsAsync()
    {
        ViewBag.Veterinarians = new SelectList(
            await _context.Veterinarians.OrderBy(v => v.FullName).ToListAsync(),
            "Id",
            "FullName");

        ViewBag.Services = new SelectList(
            await _context.Services.OrderBy(s => s.Name).ToListAsync(),
            "Id",
            "Name");
    }
}
