using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Dtos;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Controllers.Api;

// veteriner hekimlerle ilgili REST API uclari
[ApiController]
[Route("api/veterinarians")]
[Authorize(AuthenticationSchemes = AuthSchemes.Api)]
public class VeterinariansApiController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public VeterinariansApiController(AppDbContext context, IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    // GET api/veterinarians?specialty=cerrahi
    // tum veteriner hekimleri listeler (istege bagli uzmanlik filtresi)
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll([FromQuery] string? specialty)
    {
        IQueryable<Veterinarian> query = _context.Veterinarians;

        // LINQ ile uzmanlik alanina gore filtreliyoruz
        if (!string.IsNullOrWhiteSpace(specialty))
        {
            query = query.Where(v => v.Specialty.Contains(specialty));
        }

        List<Veterinarian> veterinarians = await query
            .OrderBy(v => v.FullName)
            .ToListAsync();

        // veterinerlerin verebildigi hizmetleri aliyoruz
        var mappings = await _context.VeterinarianServices
            .Select(vs => new { vs.VeterinarianId, ServiceName = vs.Service.Name })
            .ToListAsync();

        List<VeterinarianDto> result = veterinarians
            .Select(v => new VeterinarianDto
            {
                Id = v.Id,
                FullName = v.FullName,
                Specialty = v.Specialty,
                Services = mappings
                    .Where(m => m.VeterinarianId == v.Id)
                    .Select(m => m.ServiceName)
                    .OrderBy(name => name)
                    .ToList()
            })
            .ToList();

        return Ok(result);
    }

    // GET api/veterinarians/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinarianDto>> GetById(int id)
    {
        Veterinarian? veterinarian = await _context.Veterinarians.FindAsync(id);

        if (veterinarian == null)
        {
            return NotFound(new { message = "Veteriner hekim bulunamadı." });
        }

        List<string> services = await _context.VeterinarianServices
            .Where(vs => vs.VeterinarianId == id)
            .Select(vs => vs.Service.Name)
            .OrderBy(name => name)
            .ToListAsync();

        return Ok(new VeterinarianDto
        {
            Id = veterinarian.Id,
            FullName = veterinarian.FullName,
            Specialty = veterinarian.Specialty,
            Services = services
        });
    }

    // GET api/veterinarians/available?serviceId=1&date=2026-12-07
    // secilen tarihte ve hizmet icin uygun hekimleri ve saatleri getirir
    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableVeterinarianDto>>> GetAvailable(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly? date)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { message = "Geçerli bir hizmet numarası (serviceId) giriniz." });
        }

        if (date == null)
        {
            return BadRequest(new { message = "Tarih (date) zorunludur. Örnek: 2026-12-07" });
        }

        bool serviceExists = await _context.Services.AnyAsync(s => s.Id == serviceId);

        if (!serviceExists)
        {
            return NotFound(new { message = "Hizmet bulunamadı." });
        }

        List<AvailableVeterinarianDto> result =
            await _appointmentService.GetAvailableSlotsAsync(serviceId, date.Value);

        return Ok(result);
    }
}
