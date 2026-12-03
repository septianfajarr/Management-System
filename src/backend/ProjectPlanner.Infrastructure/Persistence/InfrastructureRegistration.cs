using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Common;

namespace ProjectPlanner.Infrastructure.Persistence;

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string? connectionString)
    {
        var resolvedConnectionString = string.IsNullOrWhiteSpace(connectionString)
            ? "Host=localhost;Database=projectplanner;Username=postgres"
            : connectionString;

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(resolvedConnectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IApplicationDbContext>(
            provider => provider.GetRequiredService<AppDbContext>());

        return services;
    }
}
