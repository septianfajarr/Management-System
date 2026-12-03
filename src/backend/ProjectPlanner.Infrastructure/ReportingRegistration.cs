using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Features.Notifications;
using ProjectPlanner.Application.Features.Reporting;

namespace ProjectPlanner.Infrastructure;

/// <summary>Registrasi `INotificationService`, `IReportingService`, `IProjectActivityService`.</summary>
public static class ReportingRegistration
{
    public static IServiceCollection AddInfrastructureReporting(this IServiceCollection services)
    {
        services.AddScoped<INotificationService, Notifications.NotificationService>();
        services.AddScoped<IReportingService, Reporting.ReportingService>();
        services.AddScoped<IProjectActivityService, Reporting.ReportingService>();

        return services;
    }
}
