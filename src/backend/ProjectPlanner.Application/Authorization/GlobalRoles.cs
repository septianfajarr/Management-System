namespace ProjectPlanner.Application.Authorization;

/// <summary>
/// Nama role global dan tipe claim role di access token.
/// Role global hanya menentukan hak di luar proyek; di dalam proyek penentunya
/// adalah <c>project_members.project_role</c> (lihat AUTHORIZATION.md).
/// </summary>
public static class GlobalRoles
{
    public const string ClaimType = "roles";

    public const string Administrator = "Administrator";

    public const string ProjectManager = "ProjectManager";

    public const string Member = "Member";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        Administrator,
        ProjectManager,
        Member,
    });
}
