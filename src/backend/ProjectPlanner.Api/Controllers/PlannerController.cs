using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.Planner;

namespace ProjectPlanner.Api.Controllers;

/// <summary>
/// Planner &amp; Calendar. <c>GET /api/planner/events</c> login, difilter ke proyek
/// yang boleh diakses; <c>from</c> &amp; <c>to</c> wajib.
/// </summary>
[ApiController]
[Route("api/planner")]
[Authorize]
public sealed class PlannerController : ControllerBase
{
    private const string EventsSuccessCode = "planner.events";

    private readonly IPlannerService _plannerService;

    public PlannerController(IPlannerService plannerService)
    {
        _plannerService = plannerService;
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events(
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] Guid? projectId = null,
        CancellationToken cancellationToken = default)
    {
        if (from is null || to is null || from > to)
        {
            return new ObjectResult(
                ApiProblemDetailsFactory.Create(
                    code: "validation.failed",
                    message: "Query `from` dan `to` wajib ada dengan `from <= to`.",
                    statusCode: StatusCodes.Status400BadRequest,
                    traceId: HttpContext.TraceIdentifier))
            { StatusCode = StatusCodes.Status400BadRequest };
        }

        var userId = Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? Guid.Empty.ToString());

        var events = await _plannerService.GetEventsAsync(userId, from.Value, to.Value, projectId, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success(EventsSuccessCode, "Event kalender berhasil diambil", events));
    }
}
