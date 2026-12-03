using Microsoft.AspNetCore.Mvc;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Controllers;

public class ClinicsController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    // klinikleri listeliyoruz
    [HttpGet]
    public IActionResult Index()
    {
        return View(_clinicService.GetAll());
    }

    // klinik ekleme formunu aciyoruz
    [HttpGet]
    public IActionResult Create()
    {
        return View(new Clinic());
    }

    // yeni klinik kaydediyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Clinic clinic)
    {
        if (!ModelState.IsValid)
        {
            return View(clinic);
        }

        _clinicService.Add(clinic);

        TempData["Message"] = "Klinik başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // klinik duzenleme formunu aciyoruz
    [HttpGet]
    public IActionResult Edit(int id)
    {
        Clinic? clinic = _clinicService.GetById(id);

        if (clinic == null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    // klinik bilgilerini guncelliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Clinic clinic)
    {
        if (!ModelState.IsValid)
        {
            return View(clinic);
        }

        if (!_clinicService.Update(id, clinic))
        {
            return NotFound();
        }

        TempData["Message"] = "Klinik başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // klinik silme sayfasini aciyoruz
    [HttpGet]
    public IActionResult Delete(int id)
    {
        Clinic? clinic = _clinicService.GetById(id);

        if (clinic == null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    // klinigi veritabanindan siliyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteConfirmed(int id)
    {
        if (!_clinicService.Delete(id))
        {
            return NotFound();
        }

        TempData["Message"] = "Klinik başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }
}
