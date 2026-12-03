using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Authorization;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.Projects;
using ProjectPlanner.Contracts.Projects;

namespace ProjectPlanner.Api.Controllers;

[ApiController]
[Route("api/projects")]
public sealed class ProjectsController : ControllerBase
{
    private const string ListSuccessCode = "project.list";
    private const string GetSuccessCode = "project.fetched";
    private const string CreateSuccessCode = "project.created";
    private const string UpdateSuccessCode = "project.updated";

    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? priority = null,
        [FromQuery] Guid? ownerId = null,
        [FromQuery] Guid? memberId = null,
        [FromQuery] bool includeArchived = false,
        [FromQuery] string? sort = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return CreateErrorProblem(
                "validation.failed",
                "Data yang dikirim tidak valid.",
                StatusCodes.Status400BadRequest);
        }

        var userId = GetUserId();
        var result = await _projectService.ListAsync(
            userId,
            page,
            pageSize,
            status,
            priority,
            ownerId,
            memberId,
            includeArchived,
            sort,
            cancellationToken);

        return Ok(
            ApiEnvelopeFactory.Success(
                ListSuccessCode,
                "Project berhasil diambil",
                result));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.CanCreateProject)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var ownerId = GetUserId();
        var response = await _projectService.CreateAsync(ownerId, request, cancellationToken);

        return Created(
            $"/api/projects/{response.Id}",
            ApiEnvelopeFactory.Success(
                CreateSuccessCode,
                "Project berhasil dibuat",
                response));
    }

    [HttpGet("{projectId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanViewProject)]
    public async Task<IActionResult> Get(Guid projectId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var response = await _projectService.GetAsync(userId, projectId, cancellationToken);

        return Ok(
            ApiEnvelopeFactory.Success(
                GetSuccessCode,
                "Project berhasil diambil",
                response));
    }

    [HttpPut("{projectId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageProject)]
    public async Task<IActionResult> Update(
        Guid projectId,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var response = await _projectService.UpdateAsync(userId, projectId, request, cancellationToken);

        return Ok(
            ApiEnvelopeFactory.Success(
                UpdateSuccessCode,
                "Project berhasil diperbarui",
                response));
    }

    [HttpPost("{projectId:guid}/archive")]
    [Authorize(Policy = AuthorizationPolicies.CanManageProject)]
    public async Task<IActionResult> Archive(Guid projectId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        await _projectService.ArchiveAsync(userId, projectId, cancellationToken);

        return NoContent();
    }

    [HttpPost("{projectId:guid}/restore")]
    [Authorize(Policy = AuthorizationPolicies.CanManageProject)]
    public async Task<IActionResult> Restore(Guid projectId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        await _projectService.RestoreAsync(userId, projectId, cancellationToken);

        return NoContent();
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.Parse(value ?? Guid.Empty.ToString());
    }

    private IActionResult CreateErrorProblem(
        string errorCode,
        string message,
        int statusCode)
    {
        return new ObjectResult(
            ApiProblemDetailsFactory.Create(
                code: errorCode,
                message: message,
                statusCode: statusCode,
                traceId: HttpContext.TraceIdentifier))
        { StatusCode = statusCode };
    }
}
