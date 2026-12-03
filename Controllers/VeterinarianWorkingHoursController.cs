
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.ViewModels;

namespace PatiTakip.Controllers;

public class VeterinarianWorkingHoursController : Controller
{
    private readonly AppDbContext _context;

    public VeterinarianWorkingHoursController(AppDbContext context)
    {
        _context = context;
    }

    // calisma saatlerini listeliyoruz
    [HttpGet]
    public IActionResult Index()
    {
        var hours = _context.VeterinarianWorkingHours
            .Include(w => w.Veterinarian)
            .OrderBy(w => w.Veterinarian.FullName)
            .ThenBy(w => w.WeekDay)
            .ThenBy(w => w.StartTime)
            .ToList();

        return View(hours);
    }

    // yeni kayit formunu aciyoruz
    [HttpGet]
    public IActionResult Create()
    {
        LoadVeterinarians();
        return View(new VeterinarianWorkingHourCreateViewModel());
    }

    // yeni calisma saati kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(VeterinarianWorkingHourCreateViewModel model)
    {
        LoadVeterinarians();
        ValidateWorkingHour(model);

        if (ModelState.IsValid &&
            HasConflict(model.VeterinarianId!.Value,
                        model.WeekDay!.Value,
                        model.StartTime!.Value,
                        model.EndTime!.Value))
        {
            ModelState.AddModelError(
                nameof(model.StartTime),
                "Bu saatlerde başka bir çalışma kaydı bulunuyor."
            );
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var hour = new VeterinarianWorkingHour
        {
            VeterinarianId = model.VeterinarianId!.Value,
            WeekDay = model.WeekDay!.Value,
            StartTime = model.StartTime!.Value,
            EndTime = model.EndTime!.Value
        };

        _context.VeterinarianWorkingHours.Add(hour);
        _context.SaveChanges();

        TempData["Message"] = "Çalışma saati eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // duzenleme formunu aciyoruz
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var hour = _context.VeterinarianWorkingHours.Find(id);

        if (hour == null)
        {
            return NotFound();
        }

        LoadVeterinarians();
        ViewBag.WorkingHourId = id;

        var model = new VeterinarianWorkingHourCreateViewModel
        {
            VeterinarianId = hour.VeterinarianId,
            WeekDay = hour.WeekDay,
            StartTime = hour.StartTime,
            EndTime = hour.EndTime
        };

        return View(model);
    }

    // mevcut calisma saatini guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(
        int id,
        VeterinarianWorkingHourCreateViewModel model)
    {
        var hour = _context.VeterinarianWorkingHours.Find(id);

        if (hour == null)
        {
            return NotFound();
        }

        LoadVeterinarians();
        ViewBag.WorkingHourId = id;

        ValidateWorkingHour(model);

        if (ModelState.IsValid)
        {
            if (HasConflict(
                model.VeterinarianId!.Value,
                model.WeekDay!.Value,
                model.StartTime!.Value,
                model.EndTime!.Value,
                id))
            {
                ModelState.AddModelError(
                    nameof(model.StartTime),
                    "Bu saatlerde başka bir çalışma kaydı bulunuyor."
                );
            }

            // mevcut randevular mesai disinda kalmamali
            if (LeavesAppointmentsOutsideSchedule(
                hour,
                model.VeterinarianId.Value,
                model.WeekDay.Value,
                model.StartTime.Value,
                model.EndTime.Value))
            {
                ModelState.AddModelError(
                    nameof(model.StartTime),
                    "Bu değişiklik mevcut randevuları çalışma saatleri dışında bırakıyor."
                );
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        hour.VeterinarianId = model.VeterinarianId!.Value;
        hour.WeekDay = model.WeekDay!.Value;
        hour.StartTime = model.StartTime!.Value;
        hour.EndTime = model.EndTime!.Value;

        _context.SaveChanges();

        TempData["Message"] = "Çalışma saati güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // silme onay sayfasini aciyoruz
    [HttpGet]
    public IActionResult Delete(int id)
    {
        var hour = _context.VeterinarianWorkingHours
            .Include(w => w.Veterinarian)
            .FirstOrDefault(w => w.Id == id);

        if (hour == null)
        {
            return NotFound();
        }

        return View(hour);
    }

    // calisma saatini siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        var hour = _context.VeterinarianWorkingHours.Find(id);

        if (hour == null)
        {
            return NotFound();
        }

        // randevulari koruyoruz
        if (LeavesAppointmentsOutsideSchedule(hour))
        {
            TempData["Message"] =
                "Bu çalışma saati silinemez. Mevcut randevular mesai dışında kalıyor.";

            return RedirectToAction(nameof(Index));
        }

        _context.VeterinarianWorkingHours.Remove(hour);
        _context.SaveChanges();

        TempData["Message"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Index));
    }

    // form bilgilerini kontrol ediyoruz
    private void ValidateWorkingHour(
        VeterinarianWorkingHourCreateViewModel model)
    {
        if (model.VeterinarianId.HasValue &&
            !_context.Veterinarians.Any(v =>
                v.Id == model.VeterinarianId.Value))
        {
            ModelState.AddModelError(
                nameof(model.VeterinarianId),
                "Veteriner hekim bulunamadı."
            );
        }

        if (model.StartTime.HasValue &&
            model.EndTime.HasValue &&
            model.EndTime.Value <= model.StartTime.Value)
        {
            ModelState.AddModelError(
                nameof(model.EndTime),
                "Bitiş saati başlangıçtan sonra olmalıdır."
            );
        }
    }

    // ayni gun ve veteriner icin cakisma kontrol ediyoruz
    private bool HasConflict(
        int veterinarianId,
        int weekDay,
        TimeOnly start,
        TimeOnly end,
        int excludedId = 0)
    {
        return _context.VeterinarianWorkingHours.Any(w =>
            w.Id != excludedId &&
            w.VeterinarianId == veterinarianId &&
            w.WeekDay == weekDay &&
            start < w.EndTime &&
            end > w.StartTime
        );
    }

    // mevcut randevularin mesai icinde kalmasini kontrol ediyoruz
    private bool LeavesAppointmentsOutsideSchedule(
        VeterinarianWorkingHour changedHour,
        int? newVeterinarianId = null,
        int? newWeekDay = null,
        TimeOnly? newStart = null,
        TimeOnly? newEnd = null)
    {
        var hours = _context.VeterinarianWorkingHours
            .Where(w =>
                w.Id != changedHour.Id &&
                w.VeterinarianId == changedHour.VeterinarianId &&
                w.WeekDay == changedHour.WeekDay)
            .ToList();

        var intervals = hours
            .Select(w => (Start: w.StartTime, End: w.EndTime))
            .ToList();

        // duzenlenen kayit ayni gun ve veterinere aitse ekliyoruz
        if (newVeterinarianId == changedHour.VeterinarianId &&
            newWeekDay == changedHour.WeekDay &&
            newStart.HasValue &&
            newEnd.HasValue)
        {
            intervals.Add((newStart.Value, newEnd.Value));
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        DateTime today = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, zone).Date;

        var appointments = _context.Appointments
            .Include(a => a.Service)
            .Where(a =>
                a.VeterinarianId == changedHour.VeterinarianId &&
                a.Status != "Reddedildi" &&
                a.AppointmentDate >= today)
            .ToList();

        foreach (var appointment in appointments)
        {
            int day = ((int)appointment.AppointmentDate.DayOfWeek + 6) % 7 + 1;

            if (day != changedHour.WeekDay)
            {
                continue;
            }

            DateTime endDate = appointment.AppointmentDate
                .AddMinutes(appointment.Service.DurationMinutes);

            TimeOnly start = TimeOnly.FromDateTime(
                appointment.AppointmentDate);

            TimeOnly end = TimeOnly.FromDateTime(endDate);

            bool covered = appointment.AppointmentDate.Date == endDate.Date
                && intervals.Any(i =>
                    start >= i.Start && end <= i.End);

            if (!covered)
            {
                return true;
            }
        }

        return false;
    }

    // veteriner secim listesini hazirliyoruz
    private void LoadVeterinarians()
    {
        ViewBag.Veterinarians = new SelectList(
            _context.Veterinarians
                .OrderBy(v => v.FullName)
                .ToList(),
            "Id",
            "FullName"
        );
    }
}
