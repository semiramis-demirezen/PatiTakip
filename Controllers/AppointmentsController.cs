
using PatiTakip.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using PatiTakip.Models;
using PatiTakip.Data;

namespace PatiTakip.Controllers;

public class AppointmentsController : Controller
{
    // veritabani islemleri icin context kullaniyoruz
    private readonly AppDbContext _context;

    // veritabani baglantisini controller a aliyoruz
    public AppointmentsController(AppDbContext context)
    {
        _context = context;
    }

    // randevulari iliskili bilgilerle listeliyoruz
    public IActionResult Index()
    {
        // hayvan veteriner ve hizmet bilgilerini birlikte aliyoruz
        List<Appointment> appointments = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .OrderBy(a => a.AppointmentDate)
            .ToList();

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
    public IActionResult Create(AppointmentCreateViewModel model)
    {
        // hata durumunda secim listelerinin gorunmesini sagliyoruz
        LoadFormOptions();

        // form bilgilerinin dogrulugunu kontrol ediyoruz
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // turkiye saatine gore su anki zamani aliyoruz
        TimeZoneInfo turkeyTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        DateTime currentDate = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            turkeyTimeZone
        );

        // gecmis tarih ve saatlere randevu verilmesini engelliyoruz
        if (model.AppointmentDate.Value <= currentDate)
        {
            ModelState.AddModelError(
                "AppointmentDate",
                "Randevu tarihi ve saati gelecekte olmalıdır."
            );

            return View(model);
        }

        // secilen hayvanin kayitli olup olmadigini kontrol ediyoruz
        bool petExists = _context.Pets
            .Any(p => p.Id == model.PetId.Value);

        if (!petExists)
        {
            ModelState.AddModelError(
                "PetId",
                "Seçilen evcil hayvan bulunamadı."
            );

            return View(model);
        }

        // secilen veterinerin kayitli olup olmadigini kontrol ediyoruz
        bool veterinarianExists = _context.Veterinarians
            .Any(v => v.Id == model.VeterinarianId.Value);

        if (!veterinarianExists)
        {
            ModelState.AddModelError(
                "VeterinarianId",
                "Seçilen veteriner hekim bulunamadı."
            );

            return View(model);
        }

        // secilen hizmetin bilgilerini veritabanindan aliyoruz
        Service? selectedService = _context.Services
            .Find(model.ServiceId.Value);

        // hizmet bulunamazsa hata gosteriyoruz
        if (selectedService == null)
        {
            ModelState.AddModelError(
                "ServiceId",
                "Seçilen hizmet bulunamadı."
            );

            return View(model);
        }

        // veterinerin secilen gun ve saatte calisip calismadigini kontrol ediyoruz
        if (!IsWithinWorkingHours(
            model.VeterinarianId.Value,
            model.AppointmentDate.Value,
            selectedService.DurationMinutes))
        {
            ModelState.AddModelError(
                "AppointmentDate",
                "Seçilen randevu zamanı veteriner hekimin çalışma saatleri dışında."
            );

            return View(model);
        }

        // yeni randevunun baslangic ve bitis saatlerini hesapliyoruz
        DateTime newStart = model.AppointmentDate.Value;

        DateTime newEnd = newStart.AddMinutes(
            selectedService.DurationMinutes
        );

        // ayni veterinerin reddedilmemis randevularini aliyoruz
        List<Appointment> existingAppointments = _context.Appointments
            .Include(a => a.Service)
            .Where(a =>
                a.VeterinarianId == model.VeterinarianId.Value &&
                a.Status != "Reddedildi")
            .ToList();

        // randevu saatlerinin cakisup cakismadigini kontrol ediyoruz
        bool hasConflict = existingAppointments.Any(a =>
            newStart < a.AppointmentDate.AddMinutes(
                a.Service.DurationMinutes
            ) &&
            newEnd > a.AppointmentDate
        );

        // cakisma varsa yeni randevuya izin vermiyoruz
        if (hasConflict)
        {
            ModelState.AddModelError(
                "AppointmentDate",
                "Bu veteriner hekimin seçilen saat aralığında başka bir randevusu bulunuyor."
            );

            return View(model);
        }

        // form bilgileriyle yeni randevu olusturuyoruz
        Appointment appointment = new Appointment
        {
            PetId = model.PetId.Value,
            VeterinarianId = model.VeterinarianId.Value,
            ServiceId = model.ServiceId.Value,
            AppointmentDate = model.AppointmentDate.Value,
            Status = "Bekliyor",

            // randevuyu olusturan kisinin adini kaydediyoruz
            CreatedByName = model.CreatedByName
        };

        // yeni randevuyu veritabanina ekliyoruz
        _context.Appointments.Add(appointment);

        // degisiklikleri kaydediyoruz
        _context.SaveChanges();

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
    }

    // duzenlenecek randevunun bilgilerini getiriyoruz
    [HttpGet]
    public IActionResult Edit(int id)
    {
        // randevuyu veritabaninda ariyoruz
        Appointment? appointment = _context.Appointments.Find(id);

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
    public IActionResult Edit(int id, AppointmentCreateViewModel model)
    {
        // randevuyu veritabaninda buluyoruz
        Appointment? appointment = _context.Appointments.Find(id);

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

        // turkiye saatine gore su anki zamani buluyoruz
        TimeZoneInfo turkeyTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        DateTime currentDate = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            turkeyTimeZone
        );

        // gecmis bir tarihe randevu verilmesini engelliyoruz
        if (model.AppointmentDate.Value <= currentDate)
        {
            ModelState.AddModelError(
                "AppointmentDate",
                "Randevu tarihi ve saati gelecekte olmalıdır."
            );

            return View(model);
        }

        // secilen hayvanin kayitli oldugunu kontrol ediyoruz
        bool petExists = _context.Pets
            .Any(p => p.Id == model.PetId.Value);

        if (!petExists)
        {
            ModelState.AddModelError(
                "PetId",
                "Seçilen evcil hayvan bulunamadı."
            );

            return View(model);
        }

        // secilen veterinerin kayitli oldugunu kontrol ediyoruz
        bool veterinarianExists = _context.Veterinarians
            .Any(v => v.Id == model.VeterinarianId.Value);

        if (!veterinarianExists)
        {
            ModelState.AddModelError(
                "VeterinarianId",
                "Seçilen veteriner hekim bulunamadı."
            );

            return View(model);
        }

        // secilen hizmetin bilgilerini aliyoruz
        Service? service = _context.Services
            .Find(model.ServiceId.Value);

        if (service == null)
        {
            ModelState.AddModelError(
                "ServiceId",
                "Seçilen hizmet bulunamadı."
            );

            return View(model);
        }

        // yeni randevu zamaninin mesai saatlerine uygunlugunu kontrol ediyoruz
        if (!IsWithinWorkingHours(
            model.VeterinarianId.Value,
            model.AppointmentDate.Value,
            service.DurationMinutes))
        {
            ModelState.AddModelError(
                "AppointmentDate",
                "Seçilen randevu zamanı veteriner hekimin çalışma saatleri dışında."
            );

            return View(model);
        }

        // yeni baslangic ve bitis saatlerini hesapliyoruz
        DateTime newStart = model.AppointmentDate.Value;

        DateTime newEnd = newStart.AddMinutes(
            service.DurationMinutes
        );

        // ayni veterinerin diger randevularini getiriyoruz
        List<Appointment> otherAppointments = _context.Appointments
            .Include(a => a.Service)
            .Where(a =>
                a.Id != id &&
                a.VeterinarianId == model.VeterinarianId.Value &&
                a.Status != "Reddedildi")
            .ToList();

        // diger randevularla saat cakismasi var mi kontrol ediyoruz
        bool hasConflict = otherAppointments.Any(a =>
            newStart < a.AppointmentDate.AddMinutes(
                a.Service.DurationMinutes
            ) &&
            newEnd > a.AppointmentDate
        );

        if (hasConflict)
        {
            ModelState.AddModelError(
                "AppointmentDate",
                "Bu veteriner hekimin seçilen saat aralığında başka bir randevusu bulunuyor."
            );

            return View(model);
        }

        // mevcut randevu bilgilerini guncelliyoruz
        appointment.PetId = model.PetId.Value;
        appointment.VeterinarianId = model.VeterinarianId.Value;
        appointment.ServiceId = model.ServiceId.Value;
        appointment.AppointmentDate = model.AppointmentDate.Value;
        appointment.CreatedByName = model.CreatedByName;

        // degisiklikleri veritabanina kaydediyoruz
        _context.SaveChanges();

        TempData["Message"] = "Randevu başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // silinecek randevunun bilgilerini getiriyoruz
    [HttpGet]
    public IActionResult Delete(int id)
    {
        // randevuyu iliskili bilgileriyle birlikte aliyoruz
        Appointment? appointment = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .FirstOrDefault(a => a.Id == id);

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
    public IActionResult DeleteConfirmed(int id)
    {
        // silinecek randevuyu veritabaninda ariyoruz
        Appointment? appointment = _context.Appointments.Find(id);

        if (appointment == null)
        {
            return NotFound();
        }

        // randevuyu siliyoruz
        _context.Appointments.Remove(appointment);

        // silme islemini veritabanina kaydediyoruz
        _context.SaveChanges();

        TempData["Message"] = "Randevu başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }

    // randevunun onay veya ret durumunu guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangeStatus(int id, string status)
    {
        // sadece izin verilen durumlari kabul ediyoruz
        if (status != "Onaylandı" && status != "Reddedildi")
        {
            return BadRequest();
        }

        // randevuyu hizmet bilgisiyle birlikte getiriyoruz
        Appointment? appointment = _context.Appointments
            .Include(a => a.Service)
            .FirstOrDefault(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        // onaylama sirasinda saat kontrollerini yapiyoruz
        if (status == "Onaylandı")
        {
            DateTime newStart = appointment.AppointmentDate;

            DateTime newEnd = newStart.AddMinutes(
                appointment.Service.DurationMinutes
            );

            // veterinerin mesai saatlerine uygunlugunu kontrol ediyoruz
            if (!IsWithinWorkingHours(
                appointment.VeterinarianId,
                appointment.AppointmentDate,
                appointment.Service.DurationMinutes))
            {
                TempData["Message"] =
                    "Randevu onaylanamadı. Seçilen saat veterinerin çalışma saatleri dışında.";

                return RedirectToAction(nameof(Index));
            }

            // ayni veterinerin diger aktif randevularini getiriyoruz
            List<Appointment> otherAppointments = _context.Appointments
                .Include(a => a.Service)
                .Where(a =>
                    a.Id != id &&
                    a.VeterinarianId == appointment.VeterinarianId &&
                    a.Status != "Reddedildi")
                .ToList();

            // randevu saatlerinin cakisip cakismadigini kontrol ediyoruz
            bool hasConflict = otherAppointments.Any(a =>
                newStart < a.AppointmentDate.AddMinutes(
                    a.Service.DurationMinutes
                ) &&
                newEnd > a.AppointmentDate
            );

            if (hasConflict)
            {
                TempData["Message"] =
                    "Randevu onaylanamadı. Veterinerin bu saatte başka bir randevusu var.";

                return RedirectToAction(nameof(Index));
            }
        }

        // randevunun yeni durumunu kaydediyoruz
        appointment.Status = status;

        _context.SaveChanges();

        TempData["Message"] = status == "Onaylandı"
            ? "Randevu başarıyla onaylandı."
            : "Randevu reddedildi.";

        return RedirectToAction(nameof(Index));
    }

    // randevunun veterinerin calisma saatlerine uygunlugunu kontrol ediyoruz
    private bool IsWithinWorkingHours(
        int veterinarianId,
        DateTime appointmentDate,
        int durationMinutes)
    {
        // randevunun bitis zamanini hesapliyoruz
        DateTime endDate = appointmentDate.AddMinutes(durationMinutes);

        // randevunun ayni gun icinde bitmesini kontrol ediyoruz
        if (appointmentDate.Date != endDate.Date)
        {
            return false;
        }

        // haftanin gununu pazartesi 1 pazar 7 olarak hesapliyoruz
        int weekDay = ((int)appointmentDate.DayOfWeek + 6) % 7 + 1;

        // randevunun baslangic ve bitis saatlerini aliyoruz
        TimeOnly startTime = TimeOnly.FromDateTime(appointmentDate);
        TimeOnly endTime = TimeOnly.FromDateTime(endDate);

        // veterinerin secilen gundeki calisma saatlerini aliyoruz
        var workingHours = _context.VeterinarianWorkingHours
            .Where(w =>
                w.VeterinarianId == veterinarianId &&
                w.WeekDay == weekDay)
            .ToList();

        // randevunun bir mesai araligina tamamen sigmasini kontrol ediyoruz
        bool isAvailable = workingHours.Any(w =>
            startTime >= w.StartTime &&
            endTime <= w.EndTime
        );

        return isAvailable;
    }
}
