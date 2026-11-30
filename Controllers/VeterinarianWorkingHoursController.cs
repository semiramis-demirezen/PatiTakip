using PatiTakip.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;

namespace PatiTakip.Controllers
{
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

            return View(new VeterinarianWorkingHourCreateViewModel());        }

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

        // yeni calisma saatini kaydediyoruz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(VeterinarianWorkingHourCreateViewModel model)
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

            // ayni veterinerin ayni gundeki calisma saatlerini kontrol ediyoruz
            if (model.VeterinarianId.HasValue &&
                model.WeekDay.HasValue &&
                model.StartTime.HasValue &&
                model.EndTime.HasValue &&
                model.StartTime.Value < model.EndTime.Value)
            {
                var existingHours = _context.VeterinarianWorkingHours
                    .Where(w =>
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

            // hatali bilgiler varsa formu tekrar gosteriyoruz
            if (!ModelState.IsValid)
            {
                LoadVeterinarians();
                return View(model);
            }

            // dogrulanan bilgilerle yeni calisma saati olusturuyoruz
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

    }
}
