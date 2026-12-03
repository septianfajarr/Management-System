using ProjectPlanner.Domain.Enums;

namespace ProjectPlanner.Application.Authorization;

/// <summary>
/// Hasil resolusi akses seorang user terhadap satu proyek. Administrator
/// selalu memiliki akses penuh; user lain hanya jika tercatat di
/// <c>project_members</c>.
/// </summary>
public sealed record ProjectAccess(Guid ProjectId, ProjectRole? Role, bool IsAdministrator)
{
    public static ProjectAccess None(Guid projectId) => new(projectId, null, false);

    public bool IsMember => Role is not null;

    public bool CanView => IsAdministrator || IsMember;

    public bool CanManage => IsAdministrator || Role == ProjectRole.Manager;

    public IReadOnlyList<string> Capabilities => ProjectAccessRules.GetCapabilities(this);
}
