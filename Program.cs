
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Services;

var builder = WebApplication.CreateBuilder(args);

// mvc ve api controllerlarini ekliyoruz
builder.Services.AddControllersWithViews();

// sqlite veritabani baglantisini ayarliyoruz
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// klinik servis katmanini ekliyoruz
builder.Services.AddScoped<IClinicService, ClinicService>();

var app = builder.Build();

// hata sayfalarini ayarliyoruz
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

// api adreslerini etkinlestiriyoruz
app.MapControllers();

// mvc sayfalarini etkinlestiriyoruz
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
