using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Dtos;
using PatiTakip.Models;

namespace PatiTakip.Services;

// raporlama is kurali burada yazilir
public interface IReportService
{
    // hizmet turune gore randevu sayisi ve ciro raporu
    Task<ServiceReportDto> GetServiceReportAsync(DateOnly? startDate, DateOnly? endDate);
}

public class ReportService : IReportService
{
    private readonly AppDbContext _context;

    public ReportService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceReportDto> GetServiceReportAsync(DateOnly? startDate, DateOnly? endDate)
    {
        DateTime? fromDate = startDate?.ToDateTime(TimeOnly.MinValue);
        DateTime? toDate = endDate?.ToDateTime(TimeOnly.MaxValue);

        // reddedilen randevular rapora girmez
        IQueryable<Appointment> query = _context.Appointments
            .Where(a => a.Status != AppointmentStatus.Rejected);

        // tarih araligina gore LINQ ile filtreliyoruz
        if (fromDate.HasValue)
        {
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.AppointmentDate <= toDate.Value);
        }

        // SQLite decimal toplama islemini desteklemedigi icin once verileri aliyoruz
        var rows = await query
            .Select(a => new
            {
                a.ServiceId,
                ServiceName = a.Service.Name,
                a.Service.Price,
                a.Status
            })
            .ToListAsync();

        // hizmete gore gruplayip sayi ve ciroyu hesapliyoruz
        List<ServiceReportItemDto> items = rows
            .GroupBy(r => new { r.ServiceId, r.ServiceName })
            .Select(g => new ServiceReportItemDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                AppointmentCount = g.Count(),
                Revenue = g
                    .Where(r => r.Status == AppointmentStatus.Approved || r.Status == AppointmentStatus.Completed)
                    .Sum(r => r.Price)
            })
            .OrderByDescending(i => i.Revenue)
            .ThenBy(i => i.ServiceName)
            .ToList();

        return new ServiceReportDto
        {
            From = fromDate,
            To = toDate,
            Items = items,
            TotalAppointments = items.Sum(i => i.AppointmentCount),
            TotalRevenue = items.Sum(i => i.Revenue)
        };
    }
}
