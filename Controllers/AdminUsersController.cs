using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Models;
using PatiTakip.ViewModels;

namespace PatiTakip.Controllers;

// admin panelinde kullanici yonetimi (veteriner ve uye hesaplari)
[Authorize(Roles = RoleNames.Admin)]
public class AdminUsersController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly AppDbContext _context;

    public AdminUsersController(UserManager<IdentityUser> userManager, AppDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    // kullanicilari ve rollerini listeliyoruz
    public async Task<IActionResult> Index()
    {
        List<IdentityUser> users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        List<AdminUserSummary> summaries = new List<AdminUserSummary>();

        foreach (IdentityUser user in users)
        {
            IList<string> roles = await _userManager.GetRolesAsync(user);

            summaries.Add(new AdminUserSummary
            {
                Email = user.Email ?? user.UserName ?? string.Empty,
                Role = string.Join(", ", roles)
            });
        }

        return View(summaries);
    }

    // kullanici ekleme formunu aciyoruz
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadVeterinariansAsync();

        return View(new AdminUserCreateViewModel());
    }

    // yeni kullanici hesabi olusturuyoruz
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminUserCreateViewModel model)
    {
        await LoadVeterinariansAsync();

        // sadece Veteriner ve Uye rolleri olusturulabilir
        if (model.Role != RoleNames.Veterinarian && model.Role != RoleNames.Member)
        {
            ModelState.AddModelError(nameof(model.Role), "Geçersiz rol seçildi.");
        }

        Veterinarian? veterinarian = null;

        // veteriner hesabi icin hekim kaydi secilmeli ve baska hesaba bagli olmamali
        if (model.Role == RoleNames.Veterinarian)
        {
            if (!model.VeterinarianId.HasValue)
            {
                ModelState.AddModelError(nameof(model.VeterinarianId), "Veteriner rolü için hekim seçilmelidir.");
            }
            else
            {
                veterinarian = await _context.Veterinarians.FindAsync(model.VeterinarianId.Value);

                if (veterinarian == null)
                {
                    ModelState.AddModelError(nameof(model.VeterinarianId), "Seçilen veteriner hekim bulunamadı.");
                }
                else if (veterinarian.UserId != null)
                {
                    ModelState.AddModelError(nameof(model.VeterinarianId), "Bu hekim için zaten bir hesap var.");
                }
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        IdentityUser user = new IdentityUser
        {
            UserName = model.Email,
            Email = model.Email,
            PhoneNumber = model.Phone,
            EmailConfirmed = true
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

        await _userManager.AddToRoleAsync(user, model.Role);

        if (model.Role == RoleNames.Veterinarian && veterinarian != null)
        {
            // hesabi veteriner kaydina bagliyoruz
            veterinarian.UserId = user.Id;
        }
        else if (model.Role == RoleNames.Member)
        {
            // uye icin hayvan sahibi kaydi aciyoruz
            _context.PetOwners.Add(new PetOwner
            {
                FullName = model.FullName,
                Phone = model.Phone,
                Email = model.Email,
                UserId = user.Id
            });
        }

        await _context.SaveChangesAsync();

        TempData["Message"] = "Kullanıcı hesabı başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    // hesabi olmayan veterinerleri listeye yukluyoruz
    private async Task LoadVeterinariansAsync()
    {
        List<Veterinarian> veterinarians = await _context.Veterinarians
            .Where(v => v.UserId == null)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        ViewBag.Veterinarians = new SelectList(veterinarians, "Id", "FullName");
    }
}
