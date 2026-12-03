namespace ProjectPlanner.Api.Cors;

/// <summary>
/// CORS untuk frontend Blazor. Origin diambil dari konfigurasi
/// <c>Cors:AllowedOrigins</c>; tidak pernah memakai wildcard. Policy dengan
/// credential hanya dipasang pada endpoint auth yang memakai cookie.
/// </summary>
public static class CorsRegistration
{
    public const string FrontendPolicy = "Frontend";

    public const string FrontendAuthPolicy = "FrontendAuth";

    public static IServiceCollection AddApiCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var allowedOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy => policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod());

            options.AddPolicy(FrontendAuthPolicy, policy => policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials());
        });

        return services;
    }
}
