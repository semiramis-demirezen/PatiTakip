using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Dtos;
using PatiTakip.Models;

namespace PatiTakip.Services;

// asi takvimi is kurali burada yazilir
public interface IVaccinationService
{
    // hayvanin gecmis ve yaklasan asilarini getirir (hayvan yoksa null)
    Task<PetVaccinationScheduleDto?> GetScheduleAsync(int petId);
}

public class VaccinationService : IVaccinationService
{
    private readonly AppDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public VaccinationService(AppDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    public async Task<PetVaccinationScheduleDto?> GetScheduleAsync(int petId)
    {
        Pet? pet = await _context.Pets.FindAsync(petId);

        if (pet == null)
        {
            return null;
        }

        // hayvanin tum asi kayitlarini LINQ ile aliyoruz
        List<Vaccination> vaccinations = await _context.Vaccinations
            .Where(v => v.PetId == petId)
            .OrderBy(v => v.DateAdministered)
            .ToListAsync();

        DateTime today = _appointmentService.GetTurkeyNow().Date;

        List<VaccinationDto> all = vaccinations
            .Select(v => new VaccinationDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                DateAdministered = v.DateAdministered,
                NextDoseDate = v.NextDoseDate
            })
            .ToList();

        return new PetVaccinationScheduleDto
        {
            PetId = pet.Id,
            PetName = pet.Name,

            // yapilmis asilar
            History = all
                .Where(v => v.DateAdministered.Date <= today)
                .OrderByDescending(v => v.DateAdministered)
                .ToList(),

            // sonraki doz tarihi bugun veya sonrasinda olan asilar
            Upcoming = all
                .Where(v => v.NextDoseDate.Date >= today)
                .OrderBy(v => v.NextDoseDate)
                .ToList()
        };
    }
}
