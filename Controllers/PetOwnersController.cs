using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Controllers;

public class PetOwnersController : Controller
{
    private readonly AppDbContext _context;

    // veritabani baglantisini aliyoruz
    public PetOwnersController(AppDbContext context)
    {
        _context = context;
    }

    // hayvan sahiplerini listeliyoruz
    [HttpGet]
    public IActionResult Index()
    {
        var owners = _context.PetOwners
            .Include(o => o.Pets)
            .OrderBy(o => o.FullName)
            .ToList();

        return View(owners);
    }

    // yeni hayvan sahibi ekleme formunu aciyoruz
    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetOwner());
    }

    // yeni hayvan sahibini kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(PetOwner model)
    {
        // form bilgilerini kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // hayvan sahibini veritabanina ekliyoruz
        PetOwner owner = new PetOwner
        {
            FullName = model.FullName.Trim(),
            Phone = model.Phone.Trim(),
            Email = model.Email?.Trim()
        };

        _context.PetOwners.Add(owner);
        _context.SaveChanges();

        TempData["Message"] = "Hayvan sahibi başarıyla eklendi.";

        return RedirectToAction(nameof(Index));
    }

    // duzenlenecek hayvan sahibini getiriyoruz
    [HttpGet]
    public IActionResult Edit(int id)
    {
        PetOwner? owner = _context.PetOwners.Find(id);

        if (owner == null)
        {
            return NotFound();
        }

        return View(owner);
    }

    // hayvan sahibinin bilgilerini guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, PetOwner model)
    {
        PetOwner? owner = _context.PetOwners.Find(id);

        if (owner == null)
        {
            return NotFound();
        }

        // form bilgilerini kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // mevcut hayvan sahibinin bilgilerini guncelliyoruz
        owner.FullName = model.FullName.Trim();
        owner.Phone = model.Phone.Trim();
        owner.Email = model.Email?.Trim();

        _context.SaveChanges();

        TempData["Message"] = "Hayvan sahibi başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // silinecek hayvan sahibini getiriyoruz
    [HttpGet]
    public IActionResult Delete(int id)
    {
        PetOwner? owner = _context.PetOwners
            .Include(o => o.Pets)
            .FirstOrDefault(o => o.Id == id);

        if (owner == null)
        {
            return NotFound();
        }

        return View(owner);
    }

    // hayvan sahibini veritabanindan siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        PetOwner? owner = _context.PetOwners.Find(id);

        if (owner == null)
        {
            return NotFound();
        }

        // sahibine kayitli hayvan varsa silinmesini engelliyoruz
        bool hasPets = _context.Pets
            .Any(p => p.PetOwnerId == id);

        if (hasPets)
        {
            TempData["Message"] =
                "Bu kişiye kayıtlı evcil hayvanlar bulunduğu için hayvan sahibi silinemez.";

            return RedirectToAction(nameof(Index));
        }

        // hayvan sahibini siliyoruz
        _context.PetOwners.Remove(owner);
        _context.SaveChanges();

        TempData["Message"] = "Hayvan sahibi başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }
}
