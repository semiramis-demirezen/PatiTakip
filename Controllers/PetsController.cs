using PatiTakip.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Models;
using PatiTakip.Data;

namespace PatiTakip.Controllers;

// evcil hayvanlarla ilgili sayfa isteklerini yonetir (admin paneli)
// kullanılan konular: MVC, Controller, Action, Model
// uyeler kendi hayvanlarini MemberPortal uzerinden yonetir
[Authorize(Roles = RoleNames.Admin)]
public class PetsController : Controller
{

    // veritabanina erismek icin context kullaniyoruz
    private readonly AppDbContext _context;

    // context bilgisini constructor ile aliyoruz
    public PetsController(AppDbContext context)
    {
        _context = context;
    }

    // hayvan bilgilerini veritabanindan aliyoruz
    public IActionResult Index()
    {
        // veritabanindaki hayvanlari sahipleriyle birlikte listeye aktariyoruz
        List<Pet> pets = _context.Pets
            .Include(p => p.PetOwner)
            .OrderBy(p => p.Name)
            .ToList();

        // hayvan listesini sayfaya gonderiyoruz
        return View(pets);
    }



    // GET isteği ile evcil hayvan ekleme formunu açiyor
    [HttpGet]
    public IActionResult Create()
    {
        LoadOwners();

        return View();
    }


    // formdan gönderilen bilgileri karşılar
    // anti-forgery token ile isteği doğrular
    // modelState ile form verilerini kontrol eder

    // formdan gelen hayvan bilgilerini aliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(PetCreateViewModel model)
    {
        LoadOwners();

        // secilen sahibin kayitli oldugunu kontrol ediyoruz
        if (model.PetOwnerId.HasValue &&
            !_context.PetOwners.Any(o => o.Id == model.PetOwnerId.Value))
        {
            ModelState.AddModelError(nameof(model.PetOwnerId), "Seçilen hayvan sahibi bulunamadı.");
        }

        // girilen bilgilerin dogrulugunu kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // formdan gelen bilgilerle yeni hayvan olusturuyoruz
        Pet pet = new Pet
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            Weight = model.Weight,
            PetOwnerId = model.PetOwnerId
        };

        // yeni hayvani veritabanina ekliyoruz
        _context.Pets.Add(pet);

        // yapilan degisiklikleri veritabanina kaydediyoruz
        _context.SaveChanges();

        // kayit tamamlandiginda mesaj gosteriyoruz
        TempData["Message"] = "Evcil hayvan başarıyla kaydedildi.";

        // hayvan listesine geri donuyoruz
        return RedirectToAction(nameof(Index));
    }



    //URLden gelen hayvanlarin ID sine gore detay sayfasini aciyoruz


    // secilen hayvanin bilgilerini veritabanindan aliyoruz
    public IActionResult Details(int id)
    {
        // numarasina gore hayvani buluyoruz
        Pet? pet = _context.Pets
            .Include(p => p.PetOwner)
            .FirstOrDefault(p => p.Id == id);

        // hayvan bulunamazsa 404 hatasi donduruyoruz
        if (pet == null)
        {
            return NotFound();
        }

        // bulunan hayvani detay sayfasina gonderiyoruz
        return View(pet);
    }


    // duzenlenecek hayvanin bilgilerini getiriyoruz
    [HttpGet]
    public IActionResult Edit(int id)
    {
        // hayvani veritabaninda ariyoruz
        Pet? pet = _context.Pets.Find(id);

        // hayvan bulunamazsa hata donduruyoruz
        if (pet == null)
        {
            return NotFound();
        }

        // hayvan bilgilerini forma aktariyoruz
        PetCreateViewModel model = new PetCreateViewModel
        {
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            Weight = pet.Weight,
            PetOwnerId = pet.PetOwnerId
        };

        LoadOwners();

        return View(model);
    }

    // formdan gelen yeni bilgileri kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, PetCreateViewModel model)
    {
        // duzenlenecek hayvani buluyoruz
        Pet? pet = _context.Pets.Find(id);

        // hayvan bulunamazsa hata donduruyoruz
        if (pet == null)
        {
            return NotFound();
        }

        LoadOwners();

        // secilen sahibin kayitli oldugunu kontrol ediyoruz
        if (model.PetOwnerId.HasValue &&
            !_context.PetOwners.Any(o => o.Id == model.PetOwnerId.Value))
        {
            ModelState.AddModelError(nameof(model.PetOwnerId), "Seçilen hayvan sahibi bulunamadı.");
        }

        // form bilgilerinin dogrulugunu kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // hayvanin bilgilerini guncelliyoruz
        pet.Name = model.Name;
        pet.Species = model.Species;
        pet.Breed = model.Breed;
        pet.BirthDate = model.BirthDate;
        pet.Weight = model.Weight;
        pet.PetOwnerId = model.PetOwnerId;

        // degisiklikleri veritabanina kaydediyoruz
        _context.SaveChanges();

        TempData["Message"] = "Evcil hayvan bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }


    // silinecek hayvanin bilgilerini getiriyoruz
    [HttpGet]
    public IActionResult Delete(int id)
    {
        // hayvani veritabaninda ariyoruz
        Pet? pet = _context.Pets.Find(id);

        // hayvan bulunamazsa hata donduruyoruz
        if (pet == null)
        {
            return NotFound();
        }

        // hayvani silme onay sayfasina gonderiyoruz
        return View(pet);
    }


    // onaylanan hayvani veritabanindan siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        // silinecek hayvani veritabaninda ariyoruz
        Pet? pet = _context.Pets.Find(id);

        // hayvan bulunamazsa hata donduruyoruz
        if (pet == null)
        {
            return NotFound();
        }

        // hayvanin asi kaydi olup olmadigini kontrol ediyoruz
        bool hasVaccinations = _context.Vaccinations
            .Any(v => v.PetId == id);

        // hayvanin randevusu olup olmadigini kontrol ediyoruz
        bool hasAppointments = _context.Appointments
            .Any(a => a.PetId == id);

        // asi veya randevu kaydi varsa hayvanin silinmesini engelliyoruz
        if (hasVaccinations || hasAppointments)
        {
            TempData["Message"] =
                "Bu evcil hayvanın aşı veya randevu kayıtları bulunduğu için silme işlemi yapılamadı.";

            return RedirectToAction(nameof(Index));
        }

        // hayvani silinmek uzere isaretliyoruz
        _context.Pets.Remove(pet);

        // silme islemini veritabanina kaydediyoruz
        _context.SaveChanges();

        // kullaniciya basari mesaji gosteriyoruz
        TempData["Message"] = "Evcil hayvan başarıyla silindi.";

        // hayvan listesine geri donuyoruz
        return RedirectToAction(nameof(Index));
    }

    // hayvan sahibi secim listesini hazirliyoruz
    private void LoadOwners()
    {
        ViewBag.PetOwners = new SelectList(
            _context.PetOwners
                .OrderBy(o => o.FullName)
                .ToList(),
            "Id",
            "FullName"
        );
    }
}
