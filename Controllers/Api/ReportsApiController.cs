using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatiTakip.Dtos;
using PatiTakip.Models;
using PatiTakip.Services;

namespace PatiTakip.Controllers.Api;

// raporlama REST API uclari (sadece admin)
[ApiController]
[Route("api/reports")]
[Authorize(Roles = RoleNames.Admin, AuthenticationSchemes = AuthSchemes.Api)]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    // GET api/reports/services?from=2026-12-01&to=2026-12-31
    // hizmet turune gore randevu sayisi ve ciro raporu
    [HttpGet("services")]
    public async Task<ActionResult<ServiceReportDto>> GetServiceReport(
        [FromQuery(Name = "from")] DateOnly? startDate,
        [FromQuery(Name = "to")] DateOnly? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
        {
            return BadRequest(new { message = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });
        }

        ServiceReportDto report = await _reportService.GetServiceReportAsync(startDate, endDate);

        return Ok(report);
    }
}
