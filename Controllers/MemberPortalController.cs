using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.Services;
using PatiTakip.ViewModels;

namespace PatiTakip.Controllers;

// uyenin (hayvan sahibinin) kendi hayvanlarini ve randevularini yonettigi sayfalar
// her islemde sadece giris yapan uyenin kendi verilerine erisilir
[Authorize(Roles = RoleNames.Member)]
public class MemberPortalController : Controller
{
    private readonly AppDbContext _context;
    private readonly IAccessService _accessService;
    private readonly IAppointmentService _appointmentService;

    public MemberPortalController(
        AppDbContext context,
        IAccessService accessService,
        IAppointmentService appointmentService)
    {
        _context = context;
        _accessService = accessService;
        _appointmentService = appointmentService;
    }

    // uyenin hayvanlarini listeliyoruz
    public async Task<IActionResult> Index()
    {
        PetOwner owner = await GetOwnerAsync();

        List<Pet> pets = await _context.Pets
            .Where(p => p.PetOwnerId == owner.Id)
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewBag.OwnerName = owner.FullName;

        return View(pets);
    }

    // yeni evcil hayvan formunu aciyoruz
    [HttpGet]
    public IActionResult CreatePet()
    {
        return View(new PetCreateViewModel());
    }

    // formdan gelen hayvani giris yapan uyeye ekliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePet(PetCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        PetOwner owner = await GetOwnerAsync();

        // formdan gelen PetOwnerId kullanilmaz, hayvan her zaman giris yapan uyeye eklenir
        Pet pet = new Pet
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            Weight = model.Weight,
            PetOwnerId = owner.Id
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Evcil hayvan başarıyla kaydedildi.";

        return RedirectToAction(nameof(Index));
    }

    // uyenin kendi hayvanini duzenleme formunu aciyoruz
    [HttpGet]
    public async Task<IActionResult> EditPet(int id)
    {
        Pet? pet = await FindOwnPetAsync(id);

        if (pet == null)
        {
            return NotFound();
        }

        PetCreateViewModel model = new PetCreateViewModel
        {
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            Weight = pet.Weight
        };

        ViewBag.PetId = pet.Id;

        return View(model);
    }

    // uyenin kendi hayvaninin bilgilerini guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPet(int id, PetCreateViewModel model)
    {
        Pet? pet = await FindOwnPetAsync(id);

        if (pet == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.PetId = id;

            return View(model);
        }

        pet.Name = model.Name;
        pet.Species = model.Species;
        pet.Breed = model.Breed;
        pet.BirthDate = model.BirthDate;
        pet.Weight = model.Weight;

        await _context.SaveChangesAsync();

        TempData["Message"] = "Evcil hayvan bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // silme onay sayfasini aciyoruz
    [HttpGet]
    public async Task<IActionResult> DeletePet(int id)
    {
        Pet? pet = await FindOwnPetAsync(id);

        if (pet == null)
        {
            return NotFound();
        }

        return View(pet);
    }

    // onaylanan hayvani siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePetConfirmed(int id)
    {
        Pet? pet = await FindOwnPetAsync(id);

        if (pet == null)
        {
            return NotFound();
        }

        // asi veya randevu kaydi olan hayvan silinemez
        bool hasRecords =
            await _context.Vaccinations.AnyAsync(v => v.PetId == id) ||
            await _context.Appointments.AnyAsync(a => a.PetId == id);

        if (hasRecords)
        {
            TempData["Message"] = "Aşı veya randevu kaydı bulunan hayvan silinemez.";

            return RedirectToAction(nameof(Index));
        }

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Evcil hayvan başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }

    // hayvanin asi takvimi ve muayene notlari (sadece kendi hayvani)
    public async Task<IActionResult> Health(int id)
    {
        // baska uyenin hayvani istenirse 404 donuyoruz
        Pet? pet = await FindOwnPetAsync(id);

        if (pet == null)
        {
            return NotFound();
        }

        List<Vaccination> vaccinations = await _context.Vaccinations
            .Where(v => v.PetId == id)
            .OrderBy(v => v.NextDoseDate)
            .ToListAsync();

        List<MedicalRecord> records = await _context.MedicalRecords
            .Include(m => m.Appointment)
            .Where(m => m.Appointment.PetId == id)
            .OrderByDescending(m => m.Appointment.AppointmentDate)
            .ToListAsync();

        ViewBag.Pet = pet;
        ViewBag.Records = records;

        return View(vaccinations);
    }

    // uyenin randevularini listeliyoruz
    public async Task<IActionResult> Appointments()
    {
        List<Appointment> appointments = await _accessService.VisibleAppointments(User)
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    // randevu detayi (sadece kendi randevusu)
    public async Task<IActionResult> AppointmentDetails(int id)
    {
        // baska uyenin randevusu istenirse 404 donuyoruz
        Appointment? appointment = await _accessService.VisibleAppointments(User)
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        ViewBag.Record = await _context.MedicalRecords
            .FirstOrDefaultAsync(m => m.AppointmentId == id);

        return View(appointment);
    }

    // randevu alma formunu aciyoruz
    [HttpGet]
    public async Task<IActionResult> CreateAppointment()
    {
        PetOwner owner = await GetOwnerAsync();

        await LoadAppointmentOptionsAsync(owner.Id);

        return View(new AppointmentCreateViewModel { CreatedByName = owner.FullName });
    }

    // randevu talebini kaydediyoruz (Bekliyor durumunda olusur)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAppointment(AppointmentCreateViewModel model)
    {
        PetOwner owner = await GetOwnerAsync();

        await LoadAppointmentOptionsAsync(owner.Id);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // secilen hayvan bu uyeye ait mi
        bool ownsPet = await _context.Pets.AnyAsync(p =>
            p.Id == model.PetId!.Value &&
            p.PetOwnerId == owner.Id);

        if (!ownsPet)
        {
            ModelState.AddModelError(nameof(model.PetId), "Seçilen evcil hayvan bulunamadı.");

            return View(model);
        }

        // is kurallari (mesai, cakisma vb.) servis katmaninda kontrol edilir
        BookingResult result = await _appointmentService.CreateAsync(
            model.PetId!.Value,
            model.VeterinarianId!.Value,
            model.ServiceId!.Value,
            model.AppointmentDate!.Value,
            owner.FullName);

        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Randevu oluşturulamadı.");

            return View(model);
        }

        TempData["Message"] = "Randevu talebiniz alındı. Veteriner onayı bekleniyor.";

        return RedirectToAction(nameof(Appointments));
    }

    // giris yapan uyenin hayvan sahibi kaydini getiriyoruz
    private async Task<PetOwner> GetOwnerAsync()
    {
        PetOwner? owner = await _accessService.GetOwnerAsync(User);

        if (owner != null)
        {
            return owner;
        }

        // hesabi olup hayvan sahibi kaydi olmayan uye icin kayit olusturuyoruz
        owner = new PetOwner
        {
            FullName = User.Identity?.Name ?? "Üye",
            Phone = "0000000000",
            Email = User.Identity?.Name,
            UserId = _accessService.GetUserId(User)
        };

        _context.PetOwners.Add(owner);
        await _context.SaveChangesAsync();

        return owner;
    }

    // sadece giris yapan uyenin kendi hayvanini buluyoruz
    private async Task<Pet?> FindOwnPetAsync(int petId)
    {
        PetOwner owner = await GetOwnerAsync();

        return await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == petId && p.PetOwnerId == owner.Id);
    }

    // randevu formundaki secim listelerini hazirliyoruz
    private async Task LoadAppointmentOptionsAsync(int ownerId)
    {
        ViewBag.Pets = new SelectList(
            await _context.Pets
                .Where(p => p.PetOwnerId == ownerId)
                .OrderBy(p => p.Name)
                .ToListAsync(),
            "Id",
            "Name");

        ViewBag.Veterinarians = new SelectList(
            await _context.Veterinarians.OrderBy(v => v.FullName).ToListAsync(),
            "Id",
            "FullName");

        List<Service> services = await _context.Services.OrderBy(s => s.Name).ToListAsync();

        ViewBag.Services = services
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name + " (" + s.DurationMinutes + " dakika - " + s.Price.ToString("0.##") + " TL)"
            })
            .ToList();

        // sadece bu hizmeti verebilen veterinerleri listelemek icin eslestirmeleri aliyoruz
        ViewBag.ServiceVeterinarianPairs = await _context.VeterinarianServices
            .AsNoTracking()
            .Select(vs => new { vs.ServiceId, vs.VeterinarianId })
            .ToListAsync();
    }
}
