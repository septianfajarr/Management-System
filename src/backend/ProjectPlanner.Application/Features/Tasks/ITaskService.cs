using ProjectPlanner.Contracts;
using ProjectPlanner.Contracts.Tasks;

namespace ProjectPlanner.Application.Features.Tasks;

/// <summary>
/// Use case task. Otorisasi dijamin service lewat
/// <c>IProjectAccessService</c> + <c>ProjectAccessRules</c> (anggota proyek,
/// Manager/Admin, assignee/pembuat); tidak ada controller logic bisnis.
/// </summary>
public interface ITaskService
{
    Task<PagedResponse<TaskResponse>> ListAsync(
        Guid userId,
        Guid? projectId,
        string? status,
        Guid? assignedTo,
        int page,
        int pageSize,
        bool includeArchived,
        CancellationToken cancellationToken);

    Task<TaskResponse> CreateAsync(Guid userId, CreateTaskRequest request, CancellationToken cancellationToken);

    Task<TaskResponse> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);

    Task<TaskResponse> UpdateAsync(Guid userId, Guid taskId, UpdateTaskRequest request, CancellationToken cancellationToken);

    Task<TaskResponse> UpdateStatusAsync(Guid userId, Guid taskId, UpdateTaskStatusRequest request, CancellationToken cancellationToken);

    Task<TaskResponse> MoveAsync(Guid userId, Guid taskId, MoveTaskRequest request, CancellationToken cancellationToken);

    Task ArchiveAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);

    Task RestoreAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);
}
