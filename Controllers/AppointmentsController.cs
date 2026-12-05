
using PatiTakip.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using PatiTakip.Models;
using PatiTakip.Data;
using PatiTakip.Services;

namespace PatiTakip.Controllers;

// admin panelinde tum randevulari yonetir
// randevu kurallari (mesai, cakisma vb.) AppointmentService icinde yazilidir
[Authorize(Roles = RoleNames.Admin)]
public class AppointmentsController : Controller
{
    // veritabani islemleri icin context kullaniyoruz
    private readonly AppDbContext _context;

    // randevu is kurallarini iceren servis
    private readonly IAppointmentService _appointmentService;

    // veritabani baglantisini ve servisi controller a aliyoruz
    public AppointmentsController(AppDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    // randevulari iliskili bilgilerle listeliyoruz
    public async Task<IActionResult> Index()
    {
        // hayvan veteriner ve hizmet bilgilerini birlikte aliyoruz
        List<Appointment> appointments = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    // randevu olusturma formunu gosteriyoruz
    [HttpGet]
    public IActionResult Create()
    {
        LoadFormOptions();

        return View();
    }

    // formdan gelen randevu bilgilerini aliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        // hata durumunda secim listelerinin gorunmesini sagliyoruz
        LoadFormOptions();

        // form bilgilerinin dogrulugunu kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // gecmis tarih, mesai saati ve cakisma kontrolleri serviste yapiliyor
        // zorunlu alanlarin dolu oldugunu kontrol ediyoruz
        if (!model.PetId.HasValue ||
            !model.VeterinarianId.HasValue ||
            !model.ServiceId.HasValue ||
            !model.AppointmentDate.HasValue)
        {
            ModelState.AddModelError(
                string.Empty,
                "Lutfen tum randevu bilgilerini doldurunuz.");

            return View(model);
        }

        BookingResult result = await _appointmentService.CreateAsync(
            model.PetId.Value,
            model.VeterinarianId.Value,
            model.ServiceId.Value,
            model.AppointmentDate.Value,
            model.CreatedByName);

        // kural ihlali varsa hata mesajini formda gosteriyoruz
        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Randevu oluşturulamadı.");

            return View(model);
        }

        TempData["Message"] = "Randevu başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // randevu formundaki secim listelerini hazirliyoruz
    private void LoadFormOptions()
    {
        // kayitli hayvanlari listeye aliyoruz
        ViewBag.Pets = new SelectList(
            _context.Pets
                .OrderBy(p => p.Name)
                .ToList(),
            "Id",
            "Name"
        );

        // kayitli veterinerleri listeye aliyoruz
        ViewBag.Veterinarians = new SelectList(
            _context.Veterinarians
                .OrderBy(v => v.FullName)
                .ToList(),
            "Id",
            "FullName"
        );

        // hizmetlerin adlarini ve surelerini gosteriyoruz
        ViewBag.Services = _context.Services
            .OrderBy(s => s.Name)
            .ToList()
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.DurationMinutes} dakika)"
            })
            .ToList();

        // secilen hizmeti verebilen hekimlerin kimliklerini gonderiyoruz
        ViewBag.ServiceVeterinarianPairs = _context.VeterinarianServices
            .AsNoTracking()
            .Select(vs => new { vs.ServiceId, vs.VeterinarianId })
            .ToList();
    }

    // duzenlenecek randevunun bilgilerini getiriyoruz
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        // randevuyu veritabaninda ariyoruz
        Appointment? appointment = await _context.Appointments.FindAsync(id);

        if (appointment == null)
        {
            return NotFound();
        }

        // mevcut bilgileri duzenleme formuna aktariyoruz
        AppointmentCreateViewModel model = new AppointmentCreateViewModel
        {
            PetId = appointment.PetId,
            VeterinarianId = appointment.VeterinarianId,
            ServiceId = appointment.ServiceId,
            AppointmentDate = appointment.AppointmentDate,
            CreatedByName = appointment.CreatedByName
        };

        LoadFormOptions();

        return View(model);
    }

    // formdan gelen randevu bilgilerini guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentCreateViewModel model)
    {
        // randevuyu veritabaninda buluyoruz
        Appointment? appointment = await _context.Appointments.FindAsync(id);

        if (appointment == null)
        {
            return NotFound();
        }

        // hata durumunda secim listelerini yeniden gosteriyoruz
        LoadFormOptions();

        // form bilgilerini kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // kurallari serviste kontrol edip randevuyu guncelliyoruz
        // zorunlu alanlarin dolu oldugunu kontrol ediyoruz
        if (!model.PetId.HasValue ||
            !model.VeterinarianId.HasValue ||
            !model.ServiceId.HasValue ||
            !model.AppointmentDate.HasValue)
        {
            ModelState.AddModelError(
                string.Empty,
                "Lutfen tum randevu bilgilerini doldurunuz.");

            return View(model);
        }

        BookingResult result = await _appointmentService.UpdateAsync(
            id,
            model.PetId.Value,
            model.VeterinarianId.Value,
            model.ServiceId.Value,
            model.AppointmentDate.Value,
            model.CreatedByName);

        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Randevu güncellenemedi.");

            return View(model);
        }

        TempData["Message"] = "Randevu başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // silinecek randevunun bilgilerini getiriyoruz
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        // randevuyu iliskili bilgileriyle birlikte aliyoruz
        Appointment? appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        // silme onay sayfasini gosteriyoruz
        return View(appointment);
    }

    // onaylanan randevuyu veritabanindan siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // silinecek randevuyu veritabaninda ariyoruz
        Appointment? appointment = await _context.Appointments.FindAsync(id);

        if (appointment == null)
        {
            return NotFound();
        }

        // muayene notu olan randevunun silinmesini engelliyoruz
        bool hasMedicalRecord = await _context.MedicalRecords
            .AnyAsync(m => m.AppointmentId == id);

        if (hasMedicalRecord)
        {
            TempData["Message"] =
                "Bu randevunun muayene notu bulunduğu için silme işlemi yapılamadı.";

            return RedirectToAction(nameof(Index));
        }

        // randevuyu siliyoruz
        _context.Appointments.Remove(appointment);

        // silme islemini veritabanina kaydediyoruz
        await _context.SaveChangesAsync();

        TempData["Message"] = "Randevu başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }

    // randevunun onay, ret veya tamamlandi durumunu guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, string status)
    {
        // durum gecis kurallari (mesai, cakisma vb.) serviste kontrol edilir
        BookingResult result = await _appointmentService.ChangeStatusAsync(id, status ?? string.Empty);

        if (!result.Success && result.Field == "Id")
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["Message"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        TempData["Message"] = status == AppointmentStatus.Approved
            ? "Randevu başarıyla onaylandı."
            : status == AppointmentStatus.Rejected
                ? "Randevu reddedildi."
                : "Randevu tamamlandı.";

        return RedirectToAction(nameof(Index));
    }
}
