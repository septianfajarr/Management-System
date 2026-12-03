using ProjectPlanner.Contracts;
using ProjectPlanner.Contracts.Projects;

namespace ProjectPlanner.Application.Features.Projects;

/// <summary>
/// Use case project: membuat, membaca, memperbarui, mengarsipkan, dan memulihkan
/// proyek. Implementasi berada di Infrastructure karena menyelesaikan query
/// <c>IApplicationDbContext</c> dan validasi akses via <c>IProjectAccessService</c>.
/// </summary>
public interface IProjectService
{
    Task<ProjectResponse> CreateAsync(Guid ownerId, CreateProjectRequest request, CancellationToken cancellationToken);

    Task<PagedResponse<ProjectSummaryResponse>> ListAsync(
        Guid userId,
        int page,
        int pageSize,
        string? status,
        string? priority,
        Guid? ownerId,
        Guid? memberId,
        bool includeArchived,
        string? sort,
        CancellationToken cancellationToken);

    Task<ProjectResponse> GetAsync(Guid userId, Guid projectId, CancellationToken cancellationToken);

    Task<ProjectResponse> UpdateAsync(Guid userId, Guid projectId, UpdateProjectRequest request, CancellationToken cancellationToken);

    Task ArchiveAsync(Guid userId, Guid projectId, CancellationToken cancellationToken);

    Task RestoreAsync(Guid userId, Guid projectId, CancellationToken cancellationToken);
}
