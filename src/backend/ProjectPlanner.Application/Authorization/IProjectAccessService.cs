namespace ProjectPlanner.Application.Authorization;

/// <summary>
/// Menentukan akses user ke satu proyek berdasarkan role global dan baris
/// <c>project_members</c>. Implementasi berada di Infrastructure.
/// </summary>
public interface IProjectAccessService
{
    Task<ProjectAccess> GetAccessAsync(Guid userId, Guid projectId, CancellationToken cancellationToken);
}
