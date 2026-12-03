namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Penanda alasan kegagalan otorisasi proyek, dipakai result handler untuk
/// membedakan 404 (proyek tidak boleh diketahui) dan 403 (hak kurang).
/// </summary>
public static class AuthorizationFailureCodes
{
    public const string ProjectNotFound = "project.not_found";

    public const string InsufficientProjectRole = "project.role.insufficient";
}
