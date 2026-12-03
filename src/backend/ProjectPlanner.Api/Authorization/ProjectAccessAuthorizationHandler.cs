using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ProjectPlanner.Application.Authorization;

namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Memeriksa akses proyek berdasarkan route <c>projectId</c>. Kegagalan karena
/// proyek tidak ditemukan/tidak boleh diakses memakai 404, sedangkan role proyek
/// yang kurang memakai 403 (lihat <see cref="ApiAuthorizationResultHandler"/>).
/// </summary>
public sealed class ProjectAccessAuthorizationHandler : AuthorizationHandler<ProjectAccessRequirement>
{
    private const string ProjectIdRouteKey = "projectId";

    private readonly IProjectAccessService _projectAccessService;

    public ProjectAccessAuthorizationHandler(IProjectAccessService projectAccessService)
    {
        _projectAccessService = projectAccessService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ProjectAccessRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return;
        }

        if (context.Resource is not HttpContext httpContext
            || !httpContext.Request.RouteValues.TryGetValue(ProjectIdRouteKey, out var routeValue)
            || !Guid.TryParse(routeValue?.ToString(), out var projectId))
        {
            return;
        }

        var access = await _projectAccessService.GetAccessAsync(
            userId,
            projectId,
            httpContext.RequestAborted);

        if (!access.CanView)
        {
            context.Fail(new AuthorizationFailureReason(this, AuthorizationFailureCodes.ProjectNotFound));
            return;
        }

        if (requirement.RequireManager && !access.CanManage)
        {
            context.Fail(new AuthorizationFailureReason(this, AuthorizationFailureCodes.InsufficientProjectRole));
            return;
        }

        context.Succeed(requirement);
    }
}
