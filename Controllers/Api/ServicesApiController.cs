using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Data;
using PatiTakip.Dtos;
using PatiTakip.Services;

namespace PatiTakip.Controllers.Api;

// hizmetlerle ilgili REST API uclari
[ApiController]
[Route("api/services")]
[Authorize(AuthenticationSchemes = AuthSchemes.Api)]
public class ServicesApiController : ControllerBase
{
    private readonly AppDbContext _context;

    public ServicesApiController(AppDbContext context)
    {
        _context = context;
    }

    // GET api/services
    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> GetAll()
    {
        List<ServiceDto> services = await _context.Services
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price
            })
            .ToListAsync();

        return Ok(services);
    }
}
