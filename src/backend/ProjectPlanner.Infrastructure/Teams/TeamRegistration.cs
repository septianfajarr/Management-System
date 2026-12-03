using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Features.ProjectMembers;
using ProjectPlanner.Application.Features.Teams;

namespace ProjectPlanner.Infrastructure.Teams;

/// <summary>Registrasi `ITeamService` + `IProjectMemberService`.</summary>
public static class TeamRegistration
{
    public static IServiceCollection AddInfrastructureTeams(this IServiceCollection services)
    {
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IProjectMemberService, ProjectMembers.ProjectMemberService>();

        return services;
    }
}
