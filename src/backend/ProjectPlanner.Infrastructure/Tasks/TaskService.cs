using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Application.Features.Tasks;
using ProjectPlanner.Contracts;
using ProjectPlanner.Contracts.Tasks;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Domain.Enums;
using ProjectPlanner.Infrastructure.Identity;
using TaskStatus = ProjectPlanner.Domain.Enums.TaskStatus;

namespace ProjectPlanner.Infrastructure.Tasks;

/// <summary>
/// Implementasi use case task. Otorisasi di service lewat
/// <c>IProjectAccessService</c> + <c>ProjectAccessRules</c>; task di luar
/// jangkauan diperlakukan tidak ditemukan (<c>task.not_found</c>).
/// </summary>
public sealed class TaskService : ITaskService
{
    private readonly IApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IProjectAccessService _projectAccessService;
    private readonly TimeProvider _timeProvider;

    public TaskService(
        IApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IProjectAccessService projectAccessService,
        TimeProvider timeProvider)
    {
        _context = context;
        _userManager = userManager;
        _projectAccessService = projectAccessService;
        _timeProvider = timeProvider;
    }

    public async Task<PagedResponse<TaskResponse>> ListAsync(
        Guid userId,
        Guid? projectId,
        string? status,
        Guid? assignedTo,
        int page,
        int pageSize,
        bool includeArchived,
        CancellationToken cancellationToken)
    {
        var accessibleProjectIds = await GetAccessibleProjectIdsAsync(userId, cancellationToken);

        if (projectId.HasValue && !accessibleProjectIds.Contains(projectId.Value))
        {
            return CreateEmptyPage(page, pageSize);
        }

        var query = _context.Tasks.AsNoTracking().AsQueryable();

        if (includeArchived)
        {
            query = query.IgnoreQueryFilters();
        }

        query = query.Where(task => accessibleProjectIds.Contains(task.ProjectId));

        if (projectId.HasValue)
        {
            query = query.Where(task => task.ProjectId == projectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<TaskStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(task => task.Status == parsedStatus);
        }

        if (assignedTo.HasValue)
        {
            query = query.Where(task => task.AssignedTo == assignedTo.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)Math.Max(1, pageSize));

        var items = await query
            .OrderBy(task => task.ProjectId)
            .ThenBy(task => task.Status)
            .ThenBy(task => task.SortOrder)
            .ThenBy(task => task.CreatedAt)
            .Skip(Math.Max(0, page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<TaskResponse>(
            Items: items.Select(ToResponse).ToList(),
            Page: page,
            PageSize: pageSize,
            TotalCount: totalCount,
            TotalPages: totalPages);
    }

    public async Task<TaskResponse> CreateAsync(Guid userId, CreateTaskRequest request, CancellationToken cancellationToken)
    {
        await GetAccessOrThrowAsync(userId, request.ProjectId, cancellationToken);

        if (request.AssignedTo.HasValue)
        {
            await EnsureAssigneeIsMemberAsync(request.ProjectId, request.AssignedTo.Value, cancellationToken);
        }

        var now = _timeProvider.GetUtcNow();
        var task = new ProjectTask
        {
            ProjectId = request.ProjectId,
            Title = request.Title.Trim(),
            Description = request.Description,
            Status = TaskStatus.ToDo,
            Priority = ParsePriority(request.Priority),
            SortOrder = 0,
            StartDate = request.StartDate,
            DueDate = request.DueDate,
            AssignedTo = request.AssignedTo,
            CreatedBy = userId,
            CreatedAt = now,
            UpdatedAt = now,
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync(cancellationToken);

        return ToResponse(task);
    }

    public async Task<TaskResponse> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await GetTaskOrThrowAsync(taskId, cancellationToken);
        await GetAccessOrThrowAsync(userId, task.ProjectId, cancellationToken);

        return ToResponse(task);
    }

    public async Task<TaskResponse> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await GetTaskOrThrowAsync(taskId, cancellationToken);
        var access = await GetAccessOrThrowAsync(userId, task.ProjectId, cancellationToken);

        var assigningToChanged = request.AssignedTo != task.AssignedTo;
        if (assigningToChanged && !ProjectAccessRules.CanAssignTask(access))
        {
            throw new TaskException(
                TaskErrorCodes.RoleInsufficient,
                "Hanya Manager proyek atau Administrator yang dapat mengubah assignee.",
                403);
        }

        if (!ProjectAccessRules.CanEditTask(access, userId, task.AssignedTo, task.CreatedBy))
        {
            throw new TaskException(
                TaskErrorCodes.RoleInsufficient,
                "Anda tidak memiliki hak mengubah task ini.",
                403);
        }

        if (request.AssignedTo.HasValue)
        {
            await EnsureAssigneeIsMemberAsync(task.ProjectId, request.AssignedTo.Value, cancellationToken);
        }

        var now = _timeProvider.GetUtcNow();
        var previousStatus = task.Status;

        task.Title = request.Title.Trim();
        task.Description = request.Description;
        task.AssignedTo = request.AssignedTo;
        task.Priority = request.Priority is null ? task.Priority : ParsePriority(request.Priority);
        task.StartDate = request.StartDate;
        task.DueDate = request.DueDate;

        if (request.Status is not null)
        {
            var newStatus = ParseStatus(request.Status);
            if (newStatus != previousStatus)
            {
                ApplyStatus(task, newStatus, now);
            }
        }

        task.UpdatedAt = now;

        await SaveWithConcurrencyAsync(cancellationToken);

        return ToResponse(task);
    }

    public async Task<TaskResponse> UpdateStatusAsync(Guid userId, Guid taskId, UpdateTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var task = await GetTaskOrThrowAsync(taskId, cancellationToken);
        var access = await GetAccessOrThrowAsync(userId, task.ProjectId, cancellationToken);

        if (!ProjectAccessRules.CanEditTask(access, userId, task.AssignedTo, task.CreatedBy))
        {
            throw new TaskException(
                TaskErrorCodes.RoleInsufficient,
                "Anda tidak memiliki hak mengubah task ini.",
                403);
        }

        var now = _timeProvider.GetUtcNow();
        ApplyStatus(task, ParseStatus(request.Status), now);
        task.UpdatedAt = now;

        await SaveWithConcurrencyAsync(cancellationToken);

        return ToResponse(task);
    }

    public async Task<TaskResponse> MoveAsync(Guid userId, Guid taskId, MoveTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await GetTaskOrThrowAsync(taskId, cancellationToken);
        var access = await GetAccessOrThrowAsync(userId, task.ProjectId, cancellationToken);

        if (!ProjectAccessRules.CanEditTask(access, userId, task.AssignedTo, task.CreatedBy))
        {
            throw new TaskException(
                TaskErrorCodes.RoleInsufficient,
                "Anda tidak memiliki hak memindahkan task ini.",
                403);
        }

        var now = _timeProvider.GetUtcNow();
        ApplyStatus(task, ParseStatus(request.Status), now);
        task.SortOrder = request.SortOrder;
        task.UpdatedAt = now;

        await SaveWithConcurrencyAsync(cancellationToken);

        return ToResponse(task);
    }

    public async Task ArchiveAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await GetTaskOrThrowAsync(taskId, cancellationToken);
        var access = await GetAccessOrThrowAsync(userId, task.ProjectId, cancellationToken);

        if (!ProjectAccessRules.CanArchiveTask(access))
        {
            throw new TaskException(
                TaskErrorCodes.RoleInsufficient,
                "Hanya Manager proyek atau Administrator yang dapat mengarsipkan task.",
                403);
        }

        var now = _timeProvider.GetUtcNow();
        task.ArchivedAt = now;
        task.UpdatedAt = now;

        await SaveWithConcurrencyAsync(cancellationToken);
    }

    public async Task RestoreAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        // Restore perlu menemukan task yang sudah diarsipkan; global query filter dinonaktifkan.
        var task = await _context.Tasks
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(candidate => candidate.Id == taskId, cancellationToken);

        if (task is null)
        {
            throw new TaskException(TaskErrorCodes.NotFound, "Task tidak ditemukan.", 404);
        }

        var access = await GetAccessOrThrowAsync(userId, task.ProjectId, cancellationToken);

        if (!ProjectAccessRules.CanArchiveTask(access))
        {
            throw new TaskException(
                TaskErrorCodes.RoleInsufficient,
                "Hanya Manager proyek atau Administrator yang dapat memulihkan task.",
                403);
        }

        var now = _timeProvider.GetUtcNow();
        task.ArchivedAt = null;
        task.UpdatedAt = now;

        await SaveWithConcurrencyAsync(cancellationToken);
    }

    private async Task<ProjectTask> GetTaskOrThrowAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var task = await _context.Tasks
            .FirstOrDefaultAsync(candidate => candidate.Id == taskId, cancellationToken);

        if (task is null)
        {
            throw new TaskException(TaskErrorCodes.NotFound, "Task tidak ditemukan.", 404);
        }

        return task;
    }

    private async Task<ProjectAccess> GetAccessOrThrowAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var access = await _projectAccessService.GetAccessAsync(userId, projectId, cancellationToken);

        if (!access.CanView)
        {
            throw new TaskException(TaskErrorCodes.NotFound, "Task tidak ditemukan.", 404);
        }

        return access;
    }

    private async Task EnsureAssigneeIsMemberAsync(Guid projectId, Guid assignedTo, CancellationToken cancellationToken)
    {
        var isMember = await _context.ProjectMembers
            .AsNoTracking()
            .AnyAsync(member => member.ProjectId == projectId && member.UserId == assignedTo, cancellationToken);

        if (!isMember)
        {
            throw new TaskException(
                TaskErrorCodes.AssigneeNotMember,
                "Assignee harus anggota proyek.",
                400);
        }
    }

    private async Task<List<Guid>> GetAccessibleProjectIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var isAdministrator = await IsAdministratorAsync(userId, cancellationToken);

        if (isAdministrator)
        {
            return await _context.Projects
                .AsNoTracking()
                .Select(project => project.Id)
                .ToListAsync(cancellationToken);
        }

        return await _context.ProjectMembers
            .AsNoTracking()
            .Where(member => member.UserId == userId)
            .Select(member => member.ProjectId)
            .ToListAsync(cancellationToken);
    }

    private async Task<bool> IsAdministratorAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        return user is not null && await _userManager.IsInRoleAsync(user, GlobalRoles.Administrator);
    }

    private async Task SaveWithConcurrencyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new TaskException(
                TaskErrorCodes.ConcurrencyConflict,
                "Task sudah diubah oleh permintaan lain; muat ulang data terbaru.",
                409);
        }
    }

    private static void ApplyStatus(ProjectTask task, TaskStatus newStatus, DateTimeOffset now)
    {
        task.Status = newStatus;
        task.CompletedAt = newStatus == TaskStatus.Completed ? now : null;
    }

    private static PagedResponse<TaskResponse> CreateEmptyPage(int page, int pageSize)
    {
        return new PagedResponse<TaskResponse>(
            Items: new List<TaskResponse>(),
            Page: page,
            PageSize: pageSize,
            TotalCount: 0,
            TotalPages: 0);
    }

    private static TaskResponse ToResponse(ProjectTask task)
    {
        return new TaskResponse
        {
            Id = task.Id,
            ProjectId = task.ProjectId,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status.ToString(),
            Priority = task.Priority.ToString(),
            SortOrder = task.SortOrder,
            StartDate = task.StartDate,
            DueDate = task.DueDate,
            CompletedAt = task.CompletedAt,
            AssignedTo = task.AssignedTo,
            CreatedBy = task.CreatedBy,
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt,
            ArchivedAt = task.ArchivedAt,
        };
    }

    private static TaskStatus ParseStatus(string? value)
    {
        return Enum.TryParse<TaskStatus>(value, ignoreCase: true, out var status)
            ? status
            : TaskStatus.ToDo;
    }

    private static Priority ParsePriority(string? value)
    {
        return Enum.TryParse<Priority>(value, ignoreCase: true, out var priority)
            ? priority
            : Priority.Medium;
    }
}
