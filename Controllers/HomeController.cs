using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public HomeController(AppDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    // ana sayfa: rolune gore ilgili panele yonlendiriyoruz
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(RoleNames.Member))
        {
            return RedirectToAction("Index", "MemberPortal");
        }

        if (User.IsInRole(RoleNames.Veterinarian))
        {
            return RedirectToAction("Index", "VetPortal");
        }

        // admin icin ozet bilgileri hazirliyoruz
        if (User.IsInRole(RoleNames.Admin))
        {
            DateTime now = _appointmentService.GetTurkeyNow();

            ViewData["PetCount"] = await _context.Pets.CountAsync();
            ViewData["AppointmentCount"] = await _context.Appointments.CountAsync();
            ViewData["PendingCount"] = await _context.Appointments
                .CountAsync(a => a.Status == AppointmentStatus.Pending);
            ViewData["ServiceCount"] = await _context.Services.CountAsync();

            // yaklasan randevulari listeliyoruz
            ViewBag.UpcomingAppointments = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Where(a => a.AppointmentDate >= now && a.Status != AppointmentStatus.Rejected)
                .OrderBy(a => a.AppointmentDate)
                .Take(5)
                .ToListAsync();
        }

        return View();
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
