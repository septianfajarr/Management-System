using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ProjectPlanner.Application.Authentication;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Authentication;

/// <summary>
/// Registrasi komponen autentikasi: ASP.NET Identity dengan EF store, JWT bearer,
/// antiforgery, dan use case token/auth.
/// </summary>
public static class AuthenticationRegistration
{
    public const string DefaultDevelopmentSigningKey = "projectplanner-local-development-signing-key-change-me";

    public static IServiceCollection AddInfrastructureAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var isDevelopment = string.Equals(
            configuration["ASPNETCORE_ENVIRONMENT"],
            Environments.Development,
            StringComparison.OrdinalIgnoreCase);

        var identityBuilder = services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Lockout = new LockoutOptions
            {
                AllowedForNewUsers = false,
            };
        });

        identityBuilder.AddEntityFrameworkStores<ProjectPlanner.Infrastructure.Persistence.AppDbContext>();

        var jwtSettings = new JwtSettings
        {
            Issuer = configuration["Jwt:Issuer"] ?? "ProjectPlanner",
            Audience = configuration["Jwt:Audience"] ?? "ProjectPlanner",
            SigningKey = configuration["Jwt:SigningKey"] ?? string.Empty,
            AccessTokenLifetimeMinutes = int.TryParse(
                configuration["Jwt:AccessTokenLifetimeMinutes"],
                out var accessTokenLifetimeMinutes) && accessTokenLifetimeMinutes > 0
                ? accessTokenLifetimeMinutes
                : 15,
            RefreshTokenLifetimeDays = int.TryParse(
                configuration["Jwt:RefreshTokenLifetimeDays"],
                out var refreshTokenLifetimeDays) && refreshTokenLifetimeDays > 0
                ? refreshTokenLifetimeDays
                : 30,
        };

        if (string.IsNullOrWhiteSpace(jwtSettings.SigningKey) && isDevelopment)
        {
            jwtSettings.SigningKey = DefaultDevelopmentSigningKey;
        }

        services.AddSingleton<IOptions<JwtSettings>>(new OptionsWrapper<JwtSettings>(jwtSettings));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                // Claim dipertahankan apa adanya (sub, roles, permission) agar
                // otorisasi membaca nama claim yang sama dengan yang ditulis
                // JwtTokenService.
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                };
            });

        services.AddAntiforgery();

        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IAuthService, AuthenticationService>();

        return services;
    }
}
