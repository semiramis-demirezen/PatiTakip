using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.ViewModels;

namespace PatiTakip.Controllers;

public class VeterinarianServicesController : Controller
{
    private readonly AppDbContext _context;

    public VeterinarianServicesController(AppDbContext context)
    {
        _context = context;
    }

    // veteriner hizmet eslestirmelerini listeliyoruz
    [HttpGet]
    public IActionResult Index()
    {
        var records = _context.VeterinarianServices
            .Include(vs => vs.Veterinarian)
            .Include(vs => vs.Service)
            .OrderBy(vs => vs.Veterinarian.FullName)
            .ThenBy(vs => vs.Service.Name)
            .ToList();

        return View(records);
    }

    // eslestirme ekleme formunu aciyoruz
    [HttpGet]
    public IActionResult Create()
    {
        LoadOptions();
        return View(new VeterinarianServiceCreateViewModel());
    }

    // yeni eslestirme kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(VeterinarianServiceCreateViewModel model)
    {
        LoadOptions();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool veterinarianExists = _context.Veterinarians.Any(v =>
            v.Id == model.VeterinarianId!.Value);

        bool serviceExists = _context.Services.Any(s =>
            s.Id == model.ServiceId!.Value);

        if (!veterinarianExists)
        {
            ModelState.AddModelError(
                nameof(model.VeterinarianId),
                "Veteriner bulunamadı."
            );
        }

        if (!serviceExists)
        {
            ModelState.AddModelError(
                nameof(model.ServiceId),
                "Hizmet bulunamadı."
            );
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool exists = _context.VeterinarianServices.Any(vs =>
            vs.VeterinarianId == model.VeterinarianId!.Value &&
            vs.ServiceId == model.ServiceId!.Value);

        if (exists)
        {
            ModelState.AddModelError(
                "",
                "Bu veteriner ve hizmet daha önce eşleştirilmiş."
            );

            return View(model);
        }

        var record = new VeterinarianService
        {
            VeterinarianId = model.VeterinarianId!.Value,
            ServiceId = model.ServiceId!.Value
        };

        _context.VeterinarianServices.Add(record);
        _context.SaveChanges();

        TempData["Message"] = "Veteriner ve hizmet eşleştirildi.";
        return RedirectToAction(nameof(Index));
    }

    // eslestirmeyi kaldiriyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var record = _context.VeterinarianServices.Find(id);

        if (record == null)
        {
            return NotFound();
        }

        _context.VeterinarianServices.Remove(record);
        _context.SaveChanges();

        TempData["Message"] = "Eşleştirme kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }

    // form seceneklerini getiriyoruz
    private void LoadOptions()
    {
        ViewBag.Veterinarians = new SelectList(
            _context.Veterinarians.OrderBy(v => v.FullName).ToList(),
            "Id",
            "FullName"
        );

        ViewBag.Services = new SelectList(
            _context.Services.OrderBy(s => s.Name).ToList(),
            "Id",
            "Name"
        );
    }
}
