using Microsoft.AspNetCore.Authorization;
using ProjectPlanner.Application.Authorization;

namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Memeriksa permission global dari claim access token. Permission disalin ke
/// token saat login sehingga perubahan role berlaku setelah token diperbarui.
/// </summary>
public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && context.User.HasClaim(Permissions.ClaimType, requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
