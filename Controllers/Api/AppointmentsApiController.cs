using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Dtos;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Controllers.Api;

// randevularla ilgili REST API uclari
[ApiController]
[Route("api/appointments")]
[Authorize(AuthenticationSchemes = AuthSchemes.Api)]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAccessService _accessService;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAccessService accessService, IAppointmentService appointmentService)
    {
        _accessService = accessService;
        _appointmentService = appointmentService;
    }

    // GET api/appointments
    // kullanicinin gorebildigi randevulari listeler
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll()
    {
        List<Appointment> appointments = await _accessService.VisibleAppointments(User)
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        return Ok(appointments.Select(ToDto).ToList());
    }

    // GET api/appointments/7
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        Appointment? appointment = await _accessService.VisibleAppointments(User)
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        // baskasinin randevusu icin de 404 donuyoruz
        if (appointment == null)
        {
            return NotFound(new { message = "Randevu bulunamadı." });
        }

        return Ok(ToDto(appointment));
    }

    // POST api/appointments
    // uye kendi hayvani icin Bekliyor durumunda randevu olusturur
    [HttpPost]
    [Authorize(Roles = RoleNames.Member, AuthenticationSchemes = AuthSchemes.Api)]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentRequestDto request)
    {
        PetOwner? owner = await _accessService.GetOwnerAsync(User);

        if (owner == null)
        {
            return BadRequest(new { message = "Hesabınıza bağlı hayvan sahibi kaydı bulunamadı." });
        }

        // hayvan bu uyeye ait mi
        bool ownsPet = await _accessService.VisiblePets(User).AnyAsync(p => p.Id == request.PetId!.Value);

        if (!ownsPet)
        {
            return NotFound(new { message = "Evcil hayvan bulunamadı." });
        }

        BookingResult result = await _appointmentService.CreateAsync(
            request.PetId!.Value,
            request.VeterinarianId!.Value,
            request.ServiceId!.Value,
            request.AppointmentDate!.Value,
            owner.FullName);

        if (!result.Success)
        {
            return BadRequest(new { field = result.Field, message = result.Message });
        }

        Appointment created = await _accessService.VisibleAppointments(User)
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstAsync(a => a.Id == result.Appointment!.Id);

        // 201 Created ve olusan kaydin adresi
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
    }

    // entity yerine DTO dondurmek icin donusum yapiyoruz
    private static AppointmentDto ToDto(Appointment a)
    {
        return new AppointmentDto
        {
            Id = a.Id,
            PetName = a.Pet.Name,
            ServiceName = a.Service.Name,
            DurationMinutes = a.Service.DurationMinutes,
            Price = a.Service.Price,
            VeterinarianName = a.Veterinarian.FullName,
            Start = a.AppointmentDate,
            End = a.AppointmentDate.AddMinutes(a.Service.DurationMinutes),
            Status = a.Status
        };
    }
}
