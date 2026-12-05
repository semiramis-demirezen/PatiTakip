using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiTakip.Dtos;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Controllers.Api;

// evcil hayvanlarla ilgili REST API uclari
// kullanici sadece gorme yetkisi olan hayvanlari gorebilir
[ApiController]
[Route("api/pets")]
[Authorize(AuthenticationSchemes = AuthSchemes.Api)]
public class PetsApiController : ControllerBase
{
    private readonly IAccessService _accessService;
    private readonly IVaccinationService _vaccinationService;

    public PetsApiController(IAccessService accessService, IVaccinationService vaccinationService)
    {
        _accessService = accessService;
        _vaccinationService = vaccinationService;
    }

    // GET api/pets
    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetAll()
    {
        List<PetDto> pets = await _accessService.VisiblePets(User)
            .OrderBy(p => p.Name)
            .Select(p => new PetDto
            {
                Id = p.Id,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                Weight = p.Weight
            })
            .ToListAsync();

        return Ok(pets);
    }

    // GET api/pets/5/vaccinations
    // hayvanin asi gecmisini ve yaklasan asilarini getirir
    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<PetVaccinationScheduleDto>> GetVaccinations(int id)
    {
        // baskasinin hayvani icin de 404 donuyoruz (varligini belli etmemek icin)
        bool canSee = await _accessService.VisiblePets(User).AnyAsync(p => p.Id == id);

        if (!canSee)
        {
            return NotFound(new { message = "Evcil hayvan bulunamadı." });
        }

        PetVaccinationScheduleDto? schedule = await _vaccinationService.GetScheduleAsync(id);

        if (schedule == null)
        {
            return NotFound(new { message = "Evcil hayvan bulunamadı." });
        }

        return Ok(schedule);
    }
}
