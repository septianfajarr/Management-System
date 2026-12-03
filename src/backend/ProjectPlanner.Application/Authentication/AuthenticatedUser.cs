namespace ProjectPlanner.Application.Authentication;

/// <summary>
/// Data user yang dipakai hasil autentikasi (bukan kontrak API).
/// </summary>
public sealed record AuthenticatedUser(
    Guid Id,
    string FullName,
    string Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);
