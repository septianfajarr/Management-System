using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Features.Planner;

namespace ProjectPlanner.Infrastructure.Planner;

/// <summary>
/// Registrasi <c>IPlannerService</c>.
/// </summary>
public static class PlannerRegistration
{
    public static IServiceCollection AddInfrastructurePlanner(this IServiceCollection services)
    {
        services.AddScoped<IPlannerService, PlannerService>();

        return services;
    }
}
