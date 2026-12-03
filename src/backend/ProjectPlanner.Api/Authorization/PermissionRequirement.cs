using Microsoft.AspNetCore.Authorization;

namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Menuntut permission global tertentu pada claim access token.
/// </summary>
public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string permission)
    {
        Permission = permission;
    }

    public string Permission { get; }
}
