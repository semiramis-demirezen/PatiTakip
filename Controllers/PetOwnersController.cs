using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Controllers;

// hayvan sahibi islemleri (sadece admin)
[Authorize(Roles = RoleNames.Admin)]
public class PetOwnersController : Controller
{
    // veritabani islemleri icin context kullaniyoruz
    private readonly AppDbContext _context;

    public PetOwnersController(AppDbContext context)
    {
        _context = context;
    }

    // hayvan sahiplerini ve hayvan sayilarini listeliyoruz
    public async Task<IActionResult> Index()
    {
        List<PetOwner> owners = await _context.PetOwners
            .Include(o => o.Pets)
            .OrderBy(o => o.FullName)
            .ToListAsync();

        return View(owners);
    }

    // hayvan sahibi ekleme formunu aciyoruz
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // formdan gelen hayvan sahibi bilgilerini kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FullName,Phone,Email")] PetOwner owner)
    {
        if (!ModelState.IsValid)
        {
            return View(owner);
        }

        _context.PetOwners.Add(owner);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Hayvan sahibi başarıyla kaydedildi.";

        return RedirectToAction(nameof(Index));
    }

    // duzenlenecek hayvan sahibini getiriyoruz
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        PetOwner? owner = await _context.PetOwners.FindAsync(id);

        if (owner == null)
        {
            return NotFound();
        }

        return View(owner);
    }

    // hayvan sahibi bilgilerini guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("FullName,Phone,Email")] PetOwner model)
    {
        PetOwner? owner = await _context.PetOwners.FindAsync(id);

        if (owner == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.Id = id;

            return View(model);
        }

        owner.FullName = model.FullName;
        owner.Phone = model.Phone;
        owner.Email = model.Email;

        await _context.SaveChangesAsync();

        TempData["Message"] = "Hayvan sahibi bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // silinecek hayvan sahibini getiriyoruz
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        PetOwner? owner = await _context.PetOwners
            .Include(o => o.Pets)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (owner == null)
        {
            return NotFound();
        }

        return View(owner);
    }

    // onaylanan hayvan sahibini siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        PetOwner? owner = await _context.PetOwners
            .Include(o => o.Pets)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (owner == null)
        {
            return NotFound();
        }

        // hayvani olan sahip silinemez
        if (owner.Pets.Count > 0)
        {
            TempData["Message"] = "Bu kişiye kayıtlı evcil hayvanlar bulunduğu için silme işlemi yapılamadı.";

            return RedirectToAction(nameof(Index));
        }

        // giris hesabi olan uye silinemez
        if (owner.UserId != null)
        {
            TempData["Message"] = "Kullanıcı hesabı olan hayvan sahibi silinemez.";

            return RedirectToAction(nameof(Index));
        }

        _context.PetOwners.Remove(owner);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Hayvan sahibi başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }
}
