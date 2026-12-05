using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using PatiTakip.Data;
using PatiTakip.Dtos;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Mcp;

// yapay zeka asistaninin (Claude Desktop, VS Code, MCP Inspector) cagirabilecegi araclar
// araclar MVC sayfalari ve REST API ile ayni servis katmanini kullanir
// kullanici bilgisi token'dan gelir; her arac sadece ilgili kullanicinin verisini dondurur
[McpServerToolType]
public class PatiTakipTools
{
    private readonly AppDbContext _context;
    private readonly IAppointmentService _appointmentService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IAccessService _accessService;

    public PatiTakipTools(
        AppDbContext context,
        IAppointmentService appointmentService,
        IVaccinationService vaccinationService,
        IAccessService accessService)
    {
        _context = context;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _accessService = accessService;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikteki hizmetleri numarası, süresi ve ücretiyle listeler. Diğer araçlarda kullanılacak hizmetId buradan alınır.")]
    public async Task<string> HizmetleriListele()
    {
        List<Service> services = await _context.Services
            .OrderBy(s => s.Name)
            .ToListAsync();

        if (services.Count == 0)
        {
            return "Sistemde tanımlı hizmet bulunmuyor.";
        }

        StringBuilder text = new StringBuilder();

        foreach (Service service in services)
        {
            text.AppendLine(
                "- hizmetId: " + service.Id + " | " + service.Name +
                " | " + service.DurationMinutes + " dakika | " + service.Price + " TL");
        }

        return text.ToString();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Verilen hizmet ve tarih için o gün boş olan veteriner hekimleri ve randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet numarası (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-07")] string tarih)
    {
        if (!DateOnly.TryParse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            return "Tarih okunamadı. Lütfen yyyy-MM-dd biçiminde yazın (örnek: 2026-12-07).";
        }

        Service? service = await _context.Services.FindAsync(hizmetId);

        if (service == null)
        {
            return "Hizmet bulunamadı. Hizmet numaralarını görmek için hizmetleri_listele aracını kullanın.";
        }

        List<AvailableVeterinarianDto> available = await _appointmentService.GetAvailableSlotsAsync(hizmetId, date);

        if (available.Count == 0)
        {
            return date.ToString("dd.MM.yyyy") + " tarihinde \"" + service.Name + "\" için boş veteriner saati bulunmuyor.";
        }

        StringBuilder text = new StringBuilder();
        text.AppendLine(date.ToString("dd.MM.yyyy") + " - " + service.Name + " (" + service.DurationMinutes + " dakika) için uygun saatler:");

        foreach (AvailableVeterinarianDto vet in available)
        {
            text.AppendLine(
                "- veterinerId: " + vet.VeterinarianId + " | " + vet.VeterinarianName +
                " (" + vet.Specialty + "): " + string.Join(", ", vet.Times));
        }

        return text.ToString();
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Evcil hayvanın geçmiş ve yaklaşan aşılarını döner. Kullanıcı yalnızca kendi hayvanlarını sorgulayabilir.")]
    public async Task<string> AsiTakvimi(
        ClaimsPrincipal? user,
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        if (user == null)
        {
            return "Kimlik doğrulanamadı.";
        }

        // sadece kullanicinin gorebildigi hayvanlar arasinda arama yapiyoruz
        List<Pet> pets = await FindVisiblePetsByNameAsync(user, hayvanAdi);

        if (pets.Count == 0)
        {
            return "\"" + hayvanAdi + "\" adında, hesabınıza ait bir evcil hayvan bulunamadı.";
        }

        StringBuilder text = new StringBuilder();

        foreach (Pet pet in pets)
        {
            PetVaccinationScheduleDto? schedule = await _vaccinationService.GetScheduleAsync(pet.Id);

            if (schedule == null)
            {
                continue;
            }

            text.AppendLine(pet.Name + " (hayvanId: " + pet.Id + ") aşı takvimi:");

            text.AppendLine("Yapılan aşılar:");

            if (schedule.History.Count == 0)
            {
                text.AppendLine("- Kayıt yok");
            }

            foreach (VaccinationDto v in schedule.History)
            {
                text.AppendLine("- " + v.VaccineName + " | yapıldığı tarih: " + v.DateAdministered.ToString("dd.MM.yyyy"));
            }

            text.AppendLine("Yaklaşan aşılar:");

            if (schedule.Upcoming.Count == 0)
            {
                text.AppendLine("- Yaklaşan aşı yok");
            }

            foreach (VaccinationDto v in schedule.Upcoming)
            {
                text.AppendLine("- " + v.VaccineName + " | sonraki doz: " + v.NextDoseDate.ToString("dd.MM.yyyy"));
            }
        }

        return text.ToString();
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Üyenin kendi evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. Çakışma veya uygunsuzluk varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        ClaimsPrincipal? user,
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet numarası (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Veteriner numarası (uygun_saatler aracından alınır)")] int veterinerId,
        [Description("Randevu zamanı, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-07 10:30")] string tarihSaat)
    {
        // sadece uye rolundeki kullanicilar randevu olusturabilir
        if (user == null || !user.IsInRole(RoleNames.Member))
        {
            return "Randevu oluşturma yalnızca üye (hayvan sahibi) hesapları içindir.";
        }

        if (!DateTime.TryParse(tarihSaat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime start))
        {
            return "Tarih ve saat okunamadı. Lütfen yyyy-MM-dd HH:mm biçiminde yazın (örnek: 2026-12-07 10:30).";
        }

        PetOwner? owner = await _accessService.GetOwnerAsync(user);

        if (owner == null)
        {
            return "Hesabınıza bağlı bir hayvan sahibi kaydı bulunamadı.";
        }

        List<Pet> pets = await FindVisiblePetsByNameAsync(user, hayvanAdi);

        if (pets.Count == 0)
        {
            return "\"" + hayvanAdi + "\" adında, hesabınıza ait bir evcil hayvan bulunamadı.";
        }

        if (pets.Count > 1)
        {
            return "Aynı isimde birden fazla hayvanınız var. Lütfen adı ayırt edecek şekilde güncelleyin.";
        }

        BookingResult result = await _appointmentService.CreateAsync(
            pets[0].Id,
            veterinerId,
            hizmetId,
            start,
            owner.FullName);

        if (!result.Success)
        {
            return "Randevu oluşturulamadı: " + result.Message;
        }

        return "Randevu talebi oluşturuldu (randevuId: " + result.Appointment!.Id + "). " +
               "Durum: " + result.Appointment.Status + ". Veteriner onayını bekliyor.";
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Kullanıcının görebildiği randevuları listeler (üye için kendi randevuları, veteriner için kendisine atananlar).")]
    public async Task<string> Randevularim(ClaimsPrincipal? user)
    {
        if (user == null)
        {
            return "Kimlik doğrulanamadı.";
        }

        List<Appointment> appointments = await _accessService.VisibleAppointments(user)
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        if (appointments.Count == 0)
        {
            return "Randevunuz bulunmuyor.";
        }

        StringBuilder text = new StringBuilder();

        foreach (Appointment a in appointments)
        {
            text.AppendLine(
                "- " + a.AppointmentDate.ToString("dd.MM.yyyy HH:mm") +
                " | " + a.Pet.Name +
                " | " + a.Service.Name +
                " | " + a.Veterinarian.FullName +
                " | " + a.Status);
        }

        return text.ToString();
    }

    // kullanicinin gorebildigi hayvanlar arasinda isme gore arama yapiyoruz
    private async Task<List<Pet>> FindVisiblePetsByNameAsync(ClaimsPrincipal user, string name)
    {
        List<Pet> visiblePets = await _accessService.VisiblePets(user).ToListAsync();

        return visiblePets
            .Where(p => string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
