using Microsoft.AspNetCore.Mvc;
using PatiTakip.DTOs;
using PatiTakip.Services;

namespace PatiTakip.Controllers.Api;

[ApiController]
[Route("api/clinics")]
public class ClinicsApiController : ControllerBase
{
    private readonly IClinicService _clinicService;

    public ClinicsApiController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    // tum klinikleri json olarak gonderiyoruz
    [HttpGet]
    public IActionResult GetAll()
    {
        var clinics = _clinicService.GetAll()
            .Select(c => new ClinicDto
            {
                Id = c.Id,
                Name = c.Name,
                Address = c.Address,
                Phone = c.Phone
            })
            .ToList();

        return Ok(clinics);
    }

    // istenen klinigi numarasina gore getiriyoruz
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var clinic = _clinicService.GetById(id);

        if (clinic == null)
        {
            return NotFound(new
            {
                message = "Klinik bulunamadı."
            });
        }

        var dto = new ClinicDto
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone
        };

        return Ok(dto);
    }
}
