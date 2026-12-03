using System.Collections.ObjectModel;
using ProjectPlanner.Application.Authorization;

namespace ProjectPlanner.Infrastructure.Identity;

/// <summary>
/// Sumber kebenaran tunggal pemetaan role global ke permission
/// (lihat AUTHORIZATION.md §3). Dipakai seeder dan pengujian agar keduanya
/// tidak pernah berbeda.
/// </summary>
public static class PermissionMatrix
{
    private static readonly IReadOnlyList<string> AdministratorPermissions = Array.AsReadOnly(new[]
    {
        Permissions.UserManage,
        Permissions.RoleManage,
        Permissions.ProjectCreate,
        Permissions.ProjectViewAll,
        Permissions.TeamManage,
        Permissions.ReportView,
    });

    private static readonly IReadOnlyList<string> ProjectManagerPermissions = Array.AsReadOnly(new[]
    {
        Permissions.ProjectCreate,
        Permissions.TeamManage,
        Permissions.ReportView,
    });

    private static readonly IReadOnlyList<string> MemberPermissions = Array.AsReadOnly(new[]
    {
        Permissions.ReportView,
    });

    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Roles { get; } =
        new ReadOnlyDictionary<string, IReadOnlyList<string>>(
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                [GlobalRoles.Administrator] = AdministratorPermissions,
                [GlobalRoles.ProjectManager] = ProjectManagerPermissions,
                [GlobalRoles.Member] = MemberPermissions,
            });
}
