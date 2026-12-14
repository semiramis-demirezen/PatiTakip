using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Dtos;
using PatiTakip.Models;

namespace PatiTakip.Services;

// islem sonucunu ve hata nedenini tasir
public class BookingResult
{
    public bool Success { get; set; }

    // hatanin hangi form alaniyla ilgili oldugu
    public string? Field { get; set; }

    // kullaniciya gosterilecek aciklama
    public string? Message { get; set; }

    public Appointment? Appointment { get; set; }

    public static BookingResult Ok(Appointment? appointment = null)
    {
        return new BookingResult { Success = true, Appointment = appointment };
    }

    public static BookingResult Fail(string field, string message)
    {
        return new BookingResult { Success = false, Field = field, Message = message };
    }
}

// randevu is kurallari burada yazilir
// MVC sayfalari, REST API ve MCP araclari ayni servisi kullanir
public interface IAppointmentService
{
    DateTime GetTurkeyNow();

    // belirli bir gun ve hizmet icin musait veteriner ve saatleri bulur
    Task<List<AvailableVeterinarianDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date);

    // yeni randevunun kurallara uygunlugunu kontrol eder
    Task<BookingResult> CheckAsync(int petId, int veterinarianId, int serviceId, DateTime start, int? ignoreAppointmentId = null);

    Task<BookingResult> CreateAsync(int petId, int veterinarianId, int serviceId, DateTime start, string? createdByName);

    Task<BookingResult> UpdateAsync(int appointmentId, int petId, int veterinarianId, int serviceId, DateTime start, string? createdByName);

    // onaylama, reddetme ve tamamlama islemleri
    Task<BookingResult> ChangeStatusAsync(int appointmentId, string newStatus);
}

public class AppointmentService : IAppointmentService
{
    // musait saatleri kac dakikalik adimlarla olusturacagimiz
    private const int SlotStepMinutes = 15;

    private readonly AppDbContext _context;

    public AppointmentService(AppDbContext context)
    {
        _context = context;
    }

    // turkiye saatine gore su anki zamani veriyoruz
    public DateTime GetTurkeyNow()
    {
        TimeZoneInfo turkeyTimeZone;

        try
        {
            turkeyTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        }
        catch (TimeZoneNotFoundException)
        {
            turkeyTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");
        }

        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, turkeyTimeZone);
    }

    public async Task<List<AvailableVeterinarianDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        List<AvailableVeterinarianDto> result = new List<AvailableVeterinarianDto>();

        Service? service = await _context.Services.FindAsync(serviceId);

        if (service == null)
        {
            return result;
        }

        // hizmeti verebilen veterinerleri LINQ ile aliyoruz
        List<Veterinarian> veterinarians = await _context.VeterinarianServices
            .Where(vs => vs.ServiceId == serviceId)
            .Select(vs => vs.Veterinarian)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        List<int> veterinarianIds = veterinarians.Select(v => v.Id).ToList();

        // haftanin gununu pazartesi 1 pazar 7 olarak hesapliyoruz
        int weekDay = ((int)date.DayOfWeek + 6) % 7 + 1;

        DateTime dayStart = date.ToDateTime(TimeOnly.MinValue);
        DateTime dayEnd = dayStart.AddDays(1);
        DateTime now = GetTurkeyNow();

        // veterinerlerin o gunku calisma saatlerini aliyoruz
        List<VeterinarianWorkingHour> workingHours = await _context.VeterinarianWorkingHours
            .Where(w => w.WeekDay == weekDay && veterinarianIds.Contains(w.VeterinarianId))
            .ToListAsync();

        // o gunku reddedilmemis randevulari aliyoruz
        List<Appointment> dayAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a =>
                a.AppointmentDate >= dayStart &&
                a.AppointmentDate < dayEnd &&
                a.Status != AppointmentStatus.Rejected)
            .ToListAsync();

        foreach (Veterinarian veterinarian in veterinarians)
        {
            List<string> times = new List<string>();

            List<VeterinarianWorkingHour> vetHours = workingHours
                .Where(w => w.VeterinarianId == veterinarian.Id)
                .OrderBy(w => w.StartTime)
                .ToList();

            foreach (VeterinarianWorkingHour hour in vetHours)
            {
                DateTime slotStart = dayStart.Add(hour.StartTime.ToTimeSpan());
                DateTime intervalEnd = dayStart.Add(hour.EndTime.ToTimeSpan());

                // hizmet suresi mesai araligina sigdigi surece saat uretiyoruz
                while (slotStart.AddMinutes(service.DurationMinutes) <= intervalEnd)
                {
                    DateTime currentStart = slotStart;
                    DateTime currentEnd = slotStart.AddMinutes(service.DurationMinutes);

                    // gecmis saatleri gostermiyoruz
                    bool isFuture = currentStart > now;

                    // baska bir randevuyla cakisip cakismadigini kontrol ediyoruz
                    bool isBusy = dayAppointments.Any(a =>
                        a.VeterinarianId == veterinarian.Id &&
                        currentStart < a.AppointmentDate.AddMinutes(a.Service.DurationMinutes) &&
                        currentEnd > a.AppointmentDate);

                    if (isFuture && !isBusy)
                    {
                        times.Add(currentStart.ToString("HH:mm"));
                    }

                    slotStart = slotStart.AddMinutes(SlotStepMinutes);
                }
            }

            if (times.Count > 0)
            {
                result.Add(new AvailableVeterinarianDto
                {
                    VeterinarianId = veterinarian.Id,
                    VeterinarianName = veterinarian.FullName,
                    Specialty = veterinarian.Specialty,
                    Date = date.ToString("yyyy-MM-dd"),
                    Times = times
                });
            }
        }

        return result;
    }

    public async Task<BookingResult> CheckAsync(int petId, int veterinarianId, int serviceId, DateTime start, int? ignoreAppointmentId = null)
    {
        // gecmis tarih ve saatlere randevu verilmesini engelliyoruz
        if (start <= GetTurkeyNow())
        {
            return BookingResult.Fail("AppointmentDate", "Randevu tarihi ve saati gelecekte olmalıdır.");
        }

        // secilen hayvanin kayitli olup olmadigini kontrol ediyoruz
        bool petExists = await _context.Pets.AnyAsync(p => p.Id == petId);

        if (!petExists)
        {
            return BookingResult.Fail("PetId", "Seçilen evcil hayvan bulunamadı.");
        }

        // secilen veterinerin kayitli olup olmadigini kontrol ediyoruz
        bool veterinarianExists = await _context.Veterinarians.AnyAsync(v => v.Id == veterinarianId);

        if (!veterinarianExists)
        {
            return BookingResult.Fail("VeterinarianId", "Seçilen veteriner hekim bulunamadı.");
        }

        // secilen hizmetin bilgilerini aliyoruz
        Service? service = await _context.Services.FindAsync(serviceId);

        if (service == null)
        {
            return BookingResult.Fail("ServiceId", "Seçilen hizmet bulunamadı.");
        }

        // saat, mesai ve cakisma kontrollerini yapiyoruz
        BookingResult slotResult = await CheckSlotAsync(petId, veterinarianId, service, start, ignoreAppointmentId ?? 0);

        return slotResult;
    }

    // veterinerin hizmeti verip vermedigini, mesai saatlerini ve cakismalari kontrol eder
    private async Task<BookingResult> CheckSlotAsync(int petId, int veterinarianId, Service service, DateTime start, int ignoreId)
    {
        // veteriner bu hizmeti veriyor mu
        bool providesService = await _context.VeterinarianServices
            .AnyAsync(vs => vs.VeterinarianId == veterinarianId && vs.ServiceId == service.Id);

        if (!providesService)
        {
            return BookingResult.Fail("ServiceId", "Seçilen veteriner hekim bu hizmeti vermiyor.");
        }

        // veterinerin mesai saatlerine uygunlugunu kontrol ediyoruz
        bool withinHours = await IsWithinWorkingHoursAsync(veterinarianId, start, service.DurationMinutes);

        if (!withinHours)
        {
            return BookingResult.Fail("AppointmentDate", "Seçilen randevu zamanı veteriner hekimin çalışma saatleri dışında.");
        }

        DateTime end = start.AddMinutes(service.DurationMinutes);

        // veterinerin diger aktif randevularini aliyoruz
        List<Appointment> vetAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a =>
                a.Id != ignoreId &&
                a.VeterinarianId == veterinarianId &&
                a.Status != AppointmentStatus.Rejected)
            .ToListAsync();

        // saat cakismasi var mi kontrol ediyoruz
        Appointment? vetConflict = vetAppointments.FirstOrDefault(a =>
            start < a.AppointmentDate.AddMinutes(a.Service.DurationMinutes) &&
            end > a.AppointmentDate);

        if (vetConflict != null)
        {
            string conflictRange =
                vetConflict.AppointmentDate.ToString("HH:mm") + " - " +
                vetConflict.AppointmentDate.AddMinutes(vetConflict.Service.DurationMinutes).ToString("HH:mm");

            return BookingResult.Fail(
                "AppointmentDate",
                "Bu veteriner hekimin seçilen saat aralığında başka bir randevusu bulunuyor (" + conflictRange + ").");
        }

        // ayni hayvanin ayni saatte baska randevusu olmasini engelliyoruz
        List<Appointment> petAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a =>
                a.Id != ignoreId &&
                a.PetId == petId &&
                a.Status != AppointmentStatus.Rejected)
            .ToListAsync();

        bool petConflict = petAppointments.Any(a =>
            start < a.AppointmentDate.AddMinutes(a.Service.DurationMinutes) &&
            end > a.AppointmentDate);

        if (petConflict)
        {
            return BookingResult.Fail("AppointmentDate", "Bu evcil hayvanın seçilen saat aralığında başka bir randevusu bulunuyor.");
        }

        return BookingResult.Ok();
    }

    // randevunun veterinerin calisma saatlerine tamamen sigip sigmadigini kontrol eder
    private async Task<bool> IsWithinWorkingHoursAsync(int veterinarianId, DateTime start, int durationMinutes)
    {
        DateTime end = start.AddMinutes(durationMinutes);

        // randevunun ayni gun icinde bitmesini kontrol ediyoruz
        if (start.Date != end.Date)
        {
            return false;
        }

        // haftanin gununu pazartesi 1 pazar 7 olarak hesapliyoruz
        int weekDay = ((int)start.DayOfWeek + 6) % 7 + 1;

        TimeOnly startTime = TimeOnly.FromDateTime(start);
        TimeOnly endTime = TimeOnly.FromDateTime(end);

        List<VeterinarianWorkingHour> workingHours = await _context.VeterinarianWorkingHours
            .Where(w => w.VeterinarianId == veterinarianId && w.WeekDay == weekDay)
            .ToListAsync();

        return workingHours.Any(w => startTime >= w.StartTime && endTime <= w.EndTime);
    }

    public async Task<BookingResult> CreateAsync(int petId, int veterinarianId, int serviceId, DateTime start, string? createdByName)
    {
        BookingResult check = await CheckAsync(petId, veterinarianId, serviceId, start);

        if (!check.Success)
        {
            return check;
        }

        // randevu her zaman Bekliyor durumunda olusur
        Appointment appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            AppointmentDate = start,
            Status = AppointmentStatus.Pending,
            CreatedByName = createdByName
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return BookingResult.Ok(appointment);
    }

    public async Task<BookingResult> UpdateAsync(int appointmentId, int petId, int veterinarianId, int serviceId, DateTime start, string? createdByName)
    {
        Appointment? appointment = await _context.Appointments.FindAsync(appointmentId);

        if (appointment == null)
        {
            return BookingResult.Fail("Id", "Randevu bulunamadı.");
        }

        BookingResult check = await CheckAsync(petId, veterinarianId, serviceId, start, appointmentId);

        if (!check.Success)
        {
            return check;
        }

        appointment.PetId = petId;
        appointment.VeterinarianId = veterinarianId;
        appointment.ServiceId = serviceId;
        appointment.AppointmentDate = start;
        appointment.CreatedByName = createdByName;

        await _context.SaveChangesAsync();

        return BookingResult.Ok(appointment);
    }

    public async Task<BookingResult> ChangeStatusAsync(int appointmentId, string newStatus)
    {
        // sadece izin verilen durumlari kabul ediyoruz
        if (newStatus != AppointmentStatus.Approved &&
            newStatus != AppointmentStatus.Rejected &&
            newStatus != AppointmentStatus.Completed)
        {
            return BookingResult.Fail("Status", "Geçersiz randevu durumu.");
        }

        Appointment? appointment = await _context.Appointments
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
        {
            return BookingResult.Fail("Id", "Randevu bulunamadı.");
        }

        if (newStatus == AppointmentStatus.Approved)
        {
            // sadece bekleyen veya reddedilen randevu onaylanabilir
            if (appointment.Status != AppointmentStatus.Pending &&
                appointment.Status != AppointmentStatus.Rejected)
            {
                return BookingResult.Fail("Status", "Bu randevu onaylanamaz. Mevcut durum: " + appointment.Status);
            }

            // gecmis tarihli randevularin onaylanmasini engelliyoruz
            if (appointment.AppointmentDate <= GetTurkeyNow())
            {
                return BookingResult.Fail("Status", "Geçmiş tarihli randevular onaylanamaz.");
            }

            // onaylama sirasinda mesai ve cakisma kontrollerini tekrar yapiyoruz
            BookingResult slotResult = await CheckSlotAsync(
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.Service,
                appointment.AppointmentDate,
                appointment.Id);

            if (!slotResult.Success)
            {
                return BookingResult.Fail("Status", "Randevu onaylanamadı. " + slotResult.Message);
            }
        }

        if (newStatus == AppointmentStatus.Rejected)
        {
            // tamamlanmis randevu reddedilemez
            if (appointment.Status == AppointmentStatus.Completed)
            {
                return BookingResult.Fail("Status", "Tamamlanan randevu reddedilemez.");
            }
        }

        if (newStatus == AppointmentStatus.Completed)
        {
            // sadece onaylanmis randevu tamamlanabilir
            if (appointment.Status != AppointmentStatus.Approved)
            {
                return BookingResult.Fail("Status", "Sadece onaylanmış randevular tamamlanabilir.");
            }

            // randevu bitmeden tamamlandi durumuna gecilemez
            DateTime endTime = appointment.AppointmentDate.AddMinutes(
                appointment.Service.DurationMinutes);

            if (endTime > GetTurkeyNow())
            {
                return BookingResult.Fail(
                    "Status",
                    "Randevunun bitiş saati gelmeden tamamlanamaz.");
            }
        }

        appointment.Status = newStatus;
        await _context.SaveChangesAsync();

        return BookingResult.Ok(appointment);
    }
}
