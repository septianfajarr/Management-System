using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Authorization;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.Tasks;
using ProjectPlanner.Contracts.Tasks;

namespace ProjectPlanner.Api.Controllers;

/// <summary>
/// Task Management + Kanban. Tidak ada business logic di controller; otorisasi
/// dan validasi di service + FluentValidation. Envelope <c>{success,code,message,data}</c>.
/// </summary>
[ApiController]
[Route("api/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    private const string ListSuccessCode = "task.list";
    private const string GetSuccessCode = "task.fetched";
    private const string CreateSuccessCode = "task.created";
    private const string UpdateSuccessCode = "task.updated";
    private const string StatusSuccessCode = "task.status.updated";
    private const string MoveSuccessCode = "task.moved";

    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? projectId = null,
        [FromQuery] string? status = null,
        [FromQuery] Guid? assignedTo = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return CreateErrorProblem(
                "validation.failed",
                "Data yang dikirim tidak valid.",
                StatusCodes.Status400BadRequest);
        }

        var result = await _taskService.ListAsync(
            GetUserId(),
            projectId,
            status,
            assignedTo,
            page,
            pageSize,
            includeArchived,
            cancellationToken);

        return Ok(ApiEnvelopeFactory.Success(ListSuccessCode, "Task berhasil diambil", result));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.CanCreateTask)]
    public async Task<IActionResult> Create([FromBody] CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var response = await _taskService.CreateAsync(GetUserId(), request, cancellationToken);

        return Created(
            $"/api/tasks/{response.Id}",
            ApiEnvelopeFactory.Success(CreateSuccessCode, "Task berhasil dibuat", response));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanViewTask)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var response = await _taskService.GetAsync(GetUserId(), id, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success(GetSuccessCode, "Task berhasil diambil", response));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanUpdateTask)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _taskService.UpdateAsync(GetUserId(), id, request, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success(UpdateSuccessCode, "Task berhasil diperbarui", response));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = AuthorizationPolicies.CanUpdateTask)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _taskService.UpdateStatusAsync(GetUserId(), id, request, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success(StatusSuccessCode, "Status task berhasil diubah", response));
    }

    [HttpPatch("{id:guid}/move")]
    [Authorize(Policy = AuthorizationPolicies.CanUpdateTask)]
    public async Task<IActionResult> Move(
        Guid id,
        [FromBody] MoveTaskRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _taskService.MoveAsync(GetUserId(), id, request, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success(MoveSuccessCode, "Task berhasil dipindahkan", response));
    }

    [HttpPost("{id:guid}/archive")]
    [Authorize(Policy = AuthorizationPolicies.CanDeleteTask)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await _taskService.ArchiveAsync(GetUserId(), id, cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:guid}/restore")]
    [Authorize(Policy = AuthorizationPolicies.CanDeleteTask)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        await _taskService.RestoreAsync(GetUserId(), id, cancellationToken);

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
