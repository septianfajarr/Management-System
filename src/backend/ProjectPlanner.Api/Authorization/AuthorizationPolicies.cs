namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Nama policy yang dipakai endpoint. Nama ini stabil agar mudah dicari dan
/// diuji; definisinya ada di <see cref="ApiAuthorizationRegistration"/>.
/// </summary>
public static class AuthorizationPolicies
{
    public const string CanViewProject = "CanViewProject";

    public const string CanManageProject = "CanManageProject";

    public const string CanManageProjectMembers = "CanManageProjectMembers";

    public const string CanCreateProject = "CanCreateProject";

    public const string CanViewReports = "CanViewReports";

    public const string CanManageUsers = "CanManageUsers";

    public const string CanManageRoles = "CanManageRoles";

    public const string CanManageTeams = "CanManageTeams";

    public const string CanViewTask = "CanViewTask";

    public const string CanCreateTask = "CanCreateTask";

    public const string CanUpdateTask = "CanUpdateTask";

    public const string CanDeleteTask = "CanDeleteTask";
}
