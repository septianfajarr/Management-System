using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Authorization;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.Reporting;

namespace ProjectPlanner.Api.Controllers;

/// <summary>ProjectActivity append-only `GET /api/projects/{projectId}/activities`. `CanViewProject`.</summary>
[ApiController]
[Route("api/projects/{projectId:guid}/activities")]
[Authorize(Policy = AuthorizationPolicies.CanViewProject)]
public sealed class ProjectActivitiesController : ControllerBase
{
    private readonly IProjectActivityService _projectActivityService;

    public ProjectActivitiesController(IProjectActivityService projectActivityService)
    {
        _projectActivityService = projectActivityService;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        Guid projectId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var activities = await _projectActivityService.ListAsync(
            GetUserId(),
            projectId,
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 100),
            cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("project_activity.list", "Aktivitas proyek berhasil diambil", activities));
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

        return Guid.Parse(value ?? Guid.Empty.ToString());
    }
}
