using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Features.Tasks;

namespace ProjectPlanner.Infrastructure.Tasks;

/// <summary>
/// Registrasi use case <c>ITaskService</c> di Infrastructure.
/// </summary>
public static class TaskRegistration
{
    public static IServiceCollection AddInfrastructureTasks(this IServiceCollection services)
    {
        services.AddScoped<ITaskService, TaskService>();

        return services;
    }
}
