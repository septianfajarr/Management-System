namespace ProjectPlanner.Application.Authorization;

/// <summary>
/// Permission global yang disimpan sebagai role claim dan disalin ke access
/// token sebagai claim <see cref="ClaimType"/>. Permission menentukan hak di
/// luar proyek; hak di dalam proyek memakai <see cref="ProjectAccess"/>.
/// </summary>
public static class Permissions
{
    public const string ClaimType = "permission";

    public const string UserManage = "user.manage";

    public const string RoleManage = "role.manage";

    public const string ProjectCreate = "project.create";

    public const string ProjectViewAll = "project.view.all";

    public const string TeamManage = "team.manage";

    public const string ReportView = "report.view";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        UserManage,
        RoleManage,
        ProjectCreate,
        ProjectViewAll,
        TeamManage,
        ReportView,
    });
}
