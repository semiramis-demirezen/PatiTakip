using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.ViewModels;

namespace PatiTakip.Controllers;

// giris, uye olma ve cikis islemlerini yonetir
public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly AppDbContext _context;

    public AccountController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        AppDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    // giris formunu aciyoruz
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        return View();
    }

    // formdan gelen e-posta ve sifreyi kontrol ediyoruz
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        IdentityUser? user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

            return View(model);
        }

        // sadece sitemizin kendi adreslerine yonlendiriyoruz
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // uye olma formunu aciyoruz
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View();
    }

    // yeni uye (hayvan sahibi) hesabi olusturuyoruz
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        IdentityUser user = new IdentityUser
        {
            UserName = model.Email,
            Email = model.Email,
            PhoneNumber = model.Phone
        };

        IdentityResult result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // uyeler her zaman Uye rolunde olusturulur
        await _userManager.AddToRoleAsync(user, RoleNames.Member);

        // eposta dogrulamasi olmadan onceki sahip kayitlari yeni hesaba baglanmaz
        // bu sayede baska birinin epostasi ile kayit olunup hayvanlarina erisilemez
        PetOwner owner = new PetOwner
        {
            FullName = model.FullName,
            Phone = model.Phone,
            Email = model.Email,
            UserId = user.Id
        };
        _context.PetOwners.Add(owner);

        await _context.SaveChangesAsync();

        // uyeyi otomatik giris yaptiriyoruz
        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["Message"] = "Üyeliğiniz oluşturuldu. Hoş geldiniz!";

        return RedirectToAction("Index", "MemberPortal");
    }

    // oturumu kapatiyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return RedirectToAction("Index", "Home");
    }

    // yetkisiz erisimde gosterilecek sayfa
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Denied()
    {
        return View();
    }
}
