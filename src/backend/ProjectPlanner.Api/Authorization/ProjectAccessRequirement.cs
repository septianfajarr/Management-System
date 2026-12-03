using Microsoft.AspNetCore.Authorization;

namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Menuntut akses ke proyek pada route (<c>projectId</c>). Bila
/// <see cref="RequireManager"/> aktif, hanya Administrator atau
/// <c>project_role = Manager</c> yang lolos.
/// </summary>
public sealed class ProjectAccessRequirement : IAuthorizationRequirement
{
    public ProjectAccessRequirement(bool requireManager)
    {
        RequireManager = requireManager;
    }

    public bool RequireManager { get; }
}
