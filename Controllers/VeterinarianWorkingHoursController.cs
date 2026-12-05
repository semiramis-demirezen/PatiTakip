using PatiTakip.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Controllers
{
    // veteriner calisma saatlerini sadece admin yonetir
    [Authorize(Roles = RoleNames.Admin)]
    public class VeterinarianWorkingHoursController : Controller
    {
        private readonly AppDbContext _context;

        // veritabani baglantisini aliyoruz
        public VeterinarianWorkingHoursController(AppDbContext context)
        {
            _context = context;
        }

        // veterinerlerin calisma saatlerini listeliyoruz
        [HttpGet]
        public IActionResult Index()
        {
            var workingHours = _context.VeterinarianWorkingHours
                .Include(w => w.Veterinarian)
                .OrderBy(w => w.Veterinarian.FullName)
                .ThenBy(w => w.WeekDay)
                .ThenBy(w => w.StartTime)
                .ToList();

            return View(workingHours);
        }

        // yeni calisma saati ekleme formunu aciyoruz
        [HttpGet]
        public IActionResult Create()
        {
            // veterinerleri acilir listeye yukluyoruz
            LoadVeterinarians();

            return View(new VeterinarianWorkingHourCreateViewModel());
        }

        // veteriner listesini hazirliyoruz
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

        // calisma saati bilgilerini kontrol ediyoruz (ekleme ve duzenleme icin ortak)
        private void ValidateWorkingHour(VeterinarianWorkingHourCreateViewModel model, int ignoreId)
        {
            // secilen veterinerin kayitli oldugunu kontrol ediyoruz
            if (model.VeterinarianId.HasValue &&
                !_context.Veterinarians.Any(v =>
                    v.Id == model.VeterinarianId.Value))
            {
                ModelState.AddModelError(
                    nameof(model.VeterinarianId),
                    "Seçilen veteriner hekim bulunamadı."
                );
            }

            // bitis saatinin baslangictan sonra oldugunu kontrol ediyoruz
            if (model.StartTime.HasValue &&
                model.EndTime.HasValue &&
                model.EndTime.Value <= model.StartTime.Value)
            {
                ModelState.AddModelError(
                    nameof(model.EndTime),
                    "Bitiş saati başlangıç saatinden sonra olmalıdır."
                );
            }

            // klinik saatlerinin disina cikilmasini engelliyoruz
            if (model.WeekDay.HasValue && model.StartTime.HasValue && model.EndTime.HasValue)
            {
                List<string?> schedules = _context.Clinics
                    .Select(c => c.OpeningHours)
                    .ToList();

                if (schedules.Count != 1)
                {
                    ModelState.AddModelError(nameof(model.EndTime),
                        "Tek bir klinik tanımlanmalıdır.");
                }
                else
                {
                    string hours = schedules[0] ?? string.Empty;

                    var times = System.Text.RegularExpressions.Regex.Matches(
                        hours, @"(?:[01][0-9]|2[0-3])[:.][0-5][0-9]");

                    bool weekdays = hours.Contains("Pazartesi-Cuma",
                        StringComparison.OrdinalIgnoreCase) ||
                        hours.Contains("Pzt-Cuma", StringComparison.OrdinalIgnoreCase);

                    if (!weekdays || times.Count != 2 ||
                        !TimeOnly.TryParseExact(times[0].Value.Replace('.', ':'), "HH:mm",
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out TimeOnly opening) ||
                        !TimeOnly.TryParseExact(times[1].Value.Replace('.', ':'), "HH:mm",
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out TimeOnly closing))
                    {
                        ModelState.AddModelError(nameof(model.EndTime),
                            "Klinik saatleri Pazartesi-Cuma 09.00-17.00 biçiminde olmalıdır.");
                    }
                    else if (model.WeekDay.Value > 5 ||
                             model.StartTime.Value < opening ||
                             model.EndTime.Value > closing)
                    {
                        ModelState.AddModelError(nameof(model.EndTime),
                            "Veterinerin çalışma saatleri klinik mesaisi dışında olamaz.");
                    }
                }
            }

            // ayni veterinerin ayni gundeki calisma saatlerini kontrol ediyoruz
            if (model.VeterinarianId.HasValue &&
                model.WeekDay.HasValue &&
                model.StartTime.HasValue &&
                model.EndTime.HasValue &&
                model.StartTime.Value < model.EndTime.Value)
            {
                var existingHours = _context.VeterinarianWorkingHours
                    .Where(w =>
                        w.Id != ignoreId &&
                        w.VeterinarianId == model.VeterinarianId.Value &&
                        w.WeekDay == model.WeekDay.Value)
                    .ToList();

                // saat araliklarinin cakisup cakismadigini kontrol ediyoruz
                bool hasConflict = existingHours.Any(w =>
                    model.StartTime.Value < w.EndTime &&
                    model.EndTime.Value > w.StartTime
                );

                if (hasConflict)
                {
                    ModelState.AddModelError(
                        nameof(model.StartTime),
                        "Bu veterinerin seçilen günde çakışan çalışma saatleri var."
                    );
                }
            }
        }

        // yeni calisma saatini kaydediyoruz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(VeterinarianWorkingHourCreateViewModel model)
        {
            ValidateWorkingHour(model, 0);

            // hatali bilgiler varsa formu tekrar gosteriyoruz
            if (!ModelState.IsValid)
            {
                LoadVeterinarians();
                return View(model);
            }

            // dogrulanan bilgilerle yeni calisma saati olusturuyoruz
            // eksik alanlari kontrol ediyoruz
            if (!model.VeterinarianId.HasValue ||
                !model.WeekDay.HasValue ||
                !model.StartTime.HasValue ||
                !model.EndTime.HasValue)
            {
                ModelState.AddModelError(string.Empty, "Lutfen zorunlu alanlari doldurunuz.");
                LoadVeterinarians();
                return View(model);
            }

            VeterinarianWorkingHour workingHour =
                new VeterinarianWorkingHour
                {
                    VeterinarianId = model.VeterinarianId.Value,
                    WeekDay = model.WeekDay.Value,
                    StartTime = model.StartTime.Value,
                    EndTime = model.EndTime.Value
                };

            // yeni kaydi veritabanina ekliyoruz
            _context.VeterinarianWorkingHours.Add(workingHour);
            _context.SaveChanges();

            TempData["Message"] = "Çalışma saati başarıyla eklendi.";

            return RedirectToAction(nameof(Index));
        }

        // duzenlenecek calisma saatini getiriyoruz
        [HttpGet]
        public IActionResult Edit(int id)
        {
            VeterinarianWorkingHour? workingHour = _context.VeterinarianWorkingHours.Find(id);

            if (workingHour == null)
            {
                return NotFound();
            }

            // mevcut bilgileri forma aktariyoruz
            VeterinarianWorkingHourCreateViewModel model = new VeterinarianWorkingHourCreateViewModel
            {
                VeterinarianId = workingHour.VeterinarianId,
                WeekDay = workingHour.WeekDay,
                StartTime = workingHour.StartTime,
                EndTime = workingHour.EndTime
            };

            ViewBag.WorkingHourId = id;
            LoadVeterinarians();

            return View(model);
        }

        // calisma saatini guncelliyoruz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, VeterinarianWorkingHourCreateViewModel model)
        {
            VeterinarianWorkingHour? workingHour = _context.VeterinarianWorkingHours.Find(id);

            if (workingHour == null)
            {
                return NotFound();
            }

            ValidateWorkingHour(model, id);

            if (!ModelState.IsValid)
            {
                ViewBag.WorkingHourId = id;
                LoadVeterinarians();

                return View(model);
            }

            // eksik alanlari kontrol ediyoruz
            if (!model.VeterinarianId.HasValue ||
                !model.WeekDay.HasValue ||
                !model.StartTime.HasValue ||
                !model.EndTime.HasValue)
            {
                ModelState.AddModelError(string.Empty, "Lutfen zorunlu alanlari doldurunuz.");
                ViewBag.WorkingHourId = id;
                LoadVeterinarians();
                return View(model);
            }

            workingHour.VeterinarianId = model.VeterinarianId.Value;
            workingHour.WeekDay = model.WeekDay.Value;
            workingHour.StartTime = model.StartTime.Value;
            workingHour.EndTime = model.EndTime.Value;

            _context.SaveChanges();

            TempData["Message"] = "Çalışma saati başarıyla güncellendi.";

            return RedirectToAction(nameof(Index));
        }

        // silinecek calisma saatini getiriyoruz
        [HttpGet]
        public IActionResult Delete(int id)
        {
            VeterinarianWorkingHour? workingHour = _context.VeterinarianWorkingHours
                .Include(w => w.Veterinarian)
                .FirstOrDefault(w => w.Id == id);

            if (workingHour == null)
            {
                return NotFound();
            }

            return View(workingHour);
        }

        // onaylanan calisma saatini siliyoruz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            VeterinarianWorkingHour? workingHour = _context.VeterinarianWorkingHours.Find(id);

            if (workingHour == null)
            {
                return NotFound();
            }

            _context.VeterinarianWorkingHours.Remove(workingHour);
            _context.SaveChanges();

            TempData["Message"] = "Çalışma saati başarıyla silindi.";

            return RedirectToAction(nameof(Index));
        }
    }
}
