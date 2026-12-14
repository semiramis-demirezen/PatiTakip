using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Mcp;
using PatiTakip.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// kullanici, rol ve sifre islemleri icin ASP.NET Core Identity kullaniyoruz
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    // uyeler icin en az 6 karakterlik sifre yeterli
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddErrorDescriber<TurkishIdentityErrorDescriber>();

// giris yapilmamissa / yetki yoksa gidilecek sayfalar
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";

    // API isteklerinde sayfaya yonlendirmek yerine 401 ve 403 donuyoruz
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// REST API ve MCP istemcileri icin token (Bearer) kimlik dogrulamasi ekliyoruz
builder.Services.AddAuthentication().AddBearerToken(AuthSchemes.Bearer);

// is kurallarini iceren servis katmani (MVC, REST API ve MCP ayni servisleri kullanir)
builder.Services.AddScoped<IAccessService, AccessService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IClinicService, ClinicService>();

// MCP sunucusu: yapay zeka asistanlarinin cagirabilecegi araclar
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<PatiTakipTools>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// once kimlik dogrulama, sonra yetkilendirme
app.UseAuthentication();
app.UseAuthorization();

// app.MapStaticAssets();

// MCP ucu sadece gecerli token'i olan kullanicilara aciktir
app.MapMcp("/mcp")
    .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = AuthSchemes.Bearer });

// REST API (attribute routing)
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


// gelistirme ortaminda veritabanini hazirliyoruz
using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment())
    {
        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        await context.Database.MigrateAsync();
    }

    // gerekli rolleri ve kullanici hesaplarini olusturuyoruz
    await DbSeeder.SeedAsync(
        scope.ServiceProvider, app.Configuration);
}

app.Run();
