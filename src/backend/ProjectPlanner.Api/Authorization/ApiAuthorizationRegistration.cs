using Microsoft.AspNetCore.Authorization;
using ProjectPlanner.Application.Authorization;

namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Registrasi policy otorisasi. Policy global memakai permission pada token;
/// policy proyek memakai route <c>projectId</c> dan
/// <see cref="IProjectAccessService"/>.
/// </summary>
public static class ApiAuthorizationRegistration
{
    public static IServiceCollection AddApiAuthorization(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddScoped<IAuthorizationHandler, ProjectAccessAuthorizationHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationResultHandler>();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.CanCreateProject, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(Permissions.ProjectCreate)));

            options.AddPolicy(AuthorizationPolicies.CanManageUsers, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(Permissions.UserManage)));

            options.AddPolicy(AuthorizationPolicies.CanManageRoles, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(Permissions.RoleManage)));

            options.AddPolicy(AuthorizationPolicies.CanManageTeams, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(Permissions.TeamManage)));

            options.AddPolicy(AuthorizationPolicies.CanViewProject, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new ProjectAccessRequirement(requireManager: false)));

            options.AddPolicy(AuthorizationPolicies.CanManageProject, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new ProjectAccessRequirement(requireManager: true)));

            options.AddPolicy(AuthorizationPolicies.CanManageProjectMembers, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new ProjectAccessRequirement(requireManager: true)));

            // Policy task memenukan login; otorisasi sebenarnya di TaskService
            // (keanggotaan proyek, CanEditTask/CanAssignTask/CanArchiveTask,
            // project.not_found/task.not_found). Nama policy mengikuti API.md.
            options.AddPolicy(AuthorizationPolicies.CanViewTask, policy => policy
                .RequireAuthenticatedUser());

            options.AddPolicy(AuthorizationPolicies.CanCreateTask, policy => policy
                .RequireAuthenticatedUser());

            options.AddPolicy(AuthorizationPolicies.CanUpdateTask, policy => policy
                .RequireAuthenticatedUser());

            options.AddPolicy(AuthorizationPolicies.CanDeleteTask, policy => policy
                .RequireAuthenticatedUser());

            options.AddPolicy(AuthorizationPolicies.CanViewReports, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(
                    new PermissionRequirement(Permissions.ReportView),
                    new ProjectAccessRequirement(requireManager: false)));
        });

        return services;
    }
}
