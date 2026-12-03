using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;

namespace ProjectPlanner.Infrastructure.Authorization;

public static class InfrastructureAuthorizationRegistration
{
    public static IServiceCollection AddInfrastructureAuthorization(this IServiceCollection services)
    {
        services.AddScoped<IProjectAccessService, ProjectAccessService>();

        return services;
    }
}
