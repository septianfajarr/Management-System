using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.Reporting;

namespace ProjectPlanner.Api.Controllers;

/// <summary>Reports `GET /api/reports/projects`, `GET /api/reports/tasks`. `report.view` + filter proyek akses di service.</summary>
[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ReportsController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    [HttpGet("projects")]
    public async Task<IActionResult> Projects(CancellationToken cancellationToken)
    {
        var report = await _reportingService.GetProjectsReportAsync(GetUserId(), cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("report.projects", "Laporan proyek berhasil diambil", report));
    }

    [HttpGet("tasks")]
    public async Task<IActionResult> Tasks(CancellationToken cancellationToken)
    {
        var report = await _reportingService.GetTasksReportAsync(GetUserId(), cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("report.tasks", "Laporan task berhasil diambil", report));
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

        return Guid.Parse(value ?? Guid.Empty.ToString());
    }
}
