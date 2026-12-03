using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Features.Projects;

namespace ProjectPlanner.Infrastructure.Projects;

/// <summary>
/// Registrasi use case <c>IProjectService</c> di Infrastructure.
/// </summary>
public static class ProjectRegistration
{
    public static IServiceCollection AddInfrastructureProjects(this IServiceCollection services)
    {
        services.AddScoped<IProjectService, ProjectService>();

        return services;
    }
}
