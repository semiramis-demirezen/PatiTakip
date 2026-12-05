using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using PatiTakip.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatiTakip.Models;
using PatiTakip.Data;
using PatiTakip.Services;

namespace PatiTakip.Controllers;

// asi kayitlarini admin ve veterinerler yonetir
// veteriner sadece kendi randevusu olan hayvanlarin asi kayitlarini gorur
[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Veterinarian)]
public class VaccinationsController : Controller
{
    
    // asi kayitlarini veritabanindan listeliyoruz
    public IActionResult Index()
    {
        // kullanicinin gorebildigi hayvanlarin numaralarini aliyoruz
        IQueryable<int> petIds = _accessService.VisiblePets(User).Select(p => p.Id);

        // sadece bu hayvanlara ait asilari listeye aliyoruz
        List<Vaccination> vaccinations = _context.Vaccinations
            .Include(v => v.Pet)
            .Where(v => petIds.Contains(v.PetId))
            .ToList();

        // asi listesini sayfaya gonderiyoruz
        return View(vaccinations);
    }



    // asi kaydi ekleme formunu aciyoruz
    [HttpGet]
    public IActionResult Create()
    {
        LoadPetOptions();
        return View(new VaccinationCreateViewModel());
    }

    
    // formdan gelen asi bilgilerini aliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(VaccinationCreateViewModel model)
    {
        LoadPetOptions();

        // form bilgilerinin dogrulugunu kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // kullanici sadece erisebildigi hayvani secebilir
        if (model.PetId is not int petId ||
            !_accessService.VisiblePets(User).Any(p => p.Id == petId))
        {
            ModelState.AddModelError("PetId", "Seçilen evcil hayvan geçersiz veya bu hayvana erişim yetkiniz yok.");
            return View(model);
        }

        // form bilgileriyle yeni asi kaydi olusturuyoruz
        // eksik alanlari kontrol ediyoruz
        if (!model.DateAdministered.HasValue ||
            !model.NextDoseDate.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Lutfen zorunlu alanlari doldurunuz.");
            return View(model);
        }

        Vaccination vaccination = new Vaccination
        {
            PetId = petId,
            VaccineName = model.VaccineName,
            DateAdministered = model.DateAdministered.Value,
            NextDoseDate = model.NextDoseDate.Value
        };

        // asi kaydini veritabanina ekliyoruz
        _context.Vaccinations.Add(vaccination);

        // degisiklikleri veritabanina kaydediyoruz
        _context.SaveChanges();

        // kullaniciya basari mesaji gosteriyoruz
        TempData["Message"] = "Aşı kaydı başarıyla oluşturuldu.";

        // asi kayitlari listesine donuyoruz
        return RedirectToAction(nameof(Index));
    }


    // veritabani islemleri icin context kullaniyoruz
    private readonly AppDbContext _context;

    // kullanicinin hangi hayvanlari gorebilecegini belirleyen servis
    private readonly IAccessService _accessService;

    // veritabani baglantisini controller a aliyoruz
    public VaccinationsController(AppDbContext context, IAccessService accessService)
    {
        _context = context;
        _accessService = accessService;
    }

    // yalnizca kullanicinin erisebildigi hayvanlari listeliyoruz
    private void LoadPetOptions()
    {
        var pets = _accessService.VisiblePets(User)
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Species,
                p.Breed,
                OwnerName = p.PetOwner == null ? null : p.PetOwner.FullName
            })
            .ToList();

        ViewBag.PetOptions = pets.Select(p => new SelectListItem
        {
            Value = p.Id.ToString(),
            Text = $"{p.Name} - {p.Species} / {p.Breed} - " +
                   $"{(string.IsNullOrWhiteSpace(p.OwnerName) ? "Sahibi belirtilmedi" : p.OwnerName)} (No: {p.Id})"
        }).ToList();

        ViewBag.HasPetOptions = pets.Count > 0;
    }

    // asi kaydindaki hayvani kullanici gorebiliyor mu
    private bool CanAccess(Vaccination vaccination)
    {
        return _accessService.VisiblePets(User).Any(p => p.Id == vaccination.PetId);
    }

    // duzenlenecek asi kaydinin bilgilerini getiriyoruz
    [HttpGet]
    public IActionResult Edit(int id)
    {
        // asi kaydini veritabaninda ariyoruz
        Vaccination? vaccination = _context.Vaccinations.Find(id);

        // kayit bulunamazsa veya kullanici bu hayvani goremiyorsa hata donduruyoruz
        if (vaccination == null || !CanAccess(vaccination))
        {
            return NotFound();
        }

        // mevcut bilgileri duzenleme formuna aktariyoruz
        VaccinationCreateViewModel model = new VaccinationCreateViewModel
        {
            PetId = vaccination.PetId,
            VaccineName = vaccination.VaccineName,
            DateAdministered = vaccination.DateAdministered,
            NextDoseDate = vaccination.NextDoseDate
        };

        LoadPetOptions();
        return View(model);
    }

    // formdan gelen yeni asi bilgilerini kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, VaccinationCreateViewModel model)
    {
        LoadPetOptions();

        // duzenlenecek asi kaydini buluyoruz
        Vaccination? vaccination = _context.Vaccinations.Find(id);

        // kayit bulunamazsa veya kullanici bu hayvani goremiyorsa hata donduruyoruz
        if (vaccination == null || !CanAccess(vaccination))
        {
            return NotFound();
        }

        // girilen bilgilerin dogrulugunu kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // kaydin baska bir hayvana tasinmasinda da yetki kontrolu yapiyoruz
        if (model.PetId is not int petId ||
            !_accessService.VisiblePets(User).Any(p => p.Id == petId))
        {
            ModelState.AddModelError("PetId", "Seçilen evcil hayvan geçersiz veya bu hayvana erişim yetkiniz yok.");
            return View(model);
        }

        // mevcut asi kaydinin bilgilerini guncelliyoruz
        // eksik alanlari kontrol ediyoruz
        if (!model.DateAdministered.HasValue ||
            !model.NextDoseDate.HasValue)
        {
            ModelState.AddModelError(string.Empty, "Lutfen zorunlu alanlari doldurunuz.");
            return View(model);
        }

        vaccination.PetId = petId;
        vaccination.VaccineName = model.VaccineName;
        vaccination.DateAdministered = model.DateAdministered.Value;
        vaccination.NextDoseDate = model.NextDoseDate.Value;

        // degisiklikleri veritabanina kaydediyoruz
        _context.SaveChanges();

        // basari mesajini hazirliyoruz
        TempData["Message"] = "Aşı kaydı başarıyla güncellendi.";

        // asi kayitlari listesine donuyoruz
        return RedirectToAction(nameof(Index));
    }


    // silinecek asi kaydinin bilgilerini getiriyoruz
    [HttpGet]
    public IActionResult Delete(int id)
    {
        // asi kaydini hayvanin adi ile birlikte getiriyoruz
        Vaccination? vaccination = _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefault(v => v.Id == id);

        // asi kaydi bulunamazsa veya kullanici bu hayvani goremiyorsa hata donduruyoruz
        if (vaccination == null || !CanAccess(vaccination))
        {
            return NotFound();
        }

        // asi bilgilerini silme onay sayfasina gonderiyoruz
        return View(vaccination);
    }

    // onaylanan asi kaydini veritabanindan siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        // silinecek asi kaydini buluyoruz
        Vaccination? vaccination = _context.Vaccinations.Find(id);

        // asi kaydi bulunamazsa veya kullanici bu hayvani goremiyorsa hata donduruyoruz
        if (vaccination == null || !CanAccess(vaccination))
        {
            return NotFound();
        }

        // asi kaydini silinmek uzere isaretliyoruz
        _context.Vaccinations.Remove(vaccination);

        // degisikligi veritabanina kaydediyoruz
        _context.SaveChanges();

        // kullaniciya basari mesaji gosteriyoruz
        TempData["Message"] = "Aşı kaydı başarıyla silindi.";

        // asi kayitlari listesine geri donuyoruz
        return RedirectToAction(nameof(Index));
    }


}
