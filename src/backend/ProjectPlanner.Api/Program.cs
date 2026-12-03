using FluentValidation;
using FluentValidation.AspNetCore;
using System.Threading.RateLimiting;
using ProjectPlanner.Api.Authorization;
using ProjectPlanner.Api.Commands;
using ProjectPlanner.Api.Cors;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Authentication;
using ProjectPlanner.Infrastructure.Authentication;
using ProjectPlanner.Infrastructure.Authorization;
using ProjectPlanner.Infrastructure.Identity;
using ProjectPlanner.Infrastructure.Persistence;
using ProjectPlanner.Infrastructure.Projects;
using ProjectPlanner.Infrastructure.Tasks;
using ProjectPlanner.Infrastructure.Planner;
using ProjectPlanner.Infrastructure.Teams;
using ProjectPlanner.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Validasi model menghasilkan format error yang sama dengan error API lain.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Nilai tidak valid."
                        : error.ErrorMessage)
                    .ToArray());

        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
            ApiProblemDetailsFactory.Create(
                code: "validation.failed",
                message: "Data yang dikirim tidak valid.",
                statusCode: StatusCodes.Status400BadRequest,
                traceId: context.HttpContext.TraceIdentifier,
                errors: errors));
    };
});
builder.Services.AddApiAuthorization();
builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Default"));
builder.Services.AddInfrastructureAuthentication(builder.Configuration);
builder.Services.AddInfrastructureAuthorization();
builder.Services.AddInfrastructureProjects();
builder.Services.AddInfrastructureTasks();
builder.Services.AddInfrastructurePlanner();
builder.Services.AddInfrastructureTeams();
builder.Services.AddInfrastructureReporting();

// Pastikan default scheme autentikasi ter-set ke JwtBearer (beberapa registrasi
// menambahkan AuthenticationOptions tanpa default scheme).
builder.Services.Configure<Microsoft.AspNetCore.Authentication.AuthenticationOptions>(options =>
{
    options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
});
builder.Services.AddValidatorsFromAssembly(typeof(LoginRequestValidator).Assembly);
builder.Services.AddFluentValidationAutoValidation();

// Antiforgery double-submit untuk endpoint ber-cookie: request token dikirim
// klien pada header, cookie HttpOnly dikirim otomatis browser.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(
        "auth.login",
        context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
            }));

    options.AddPolicy(
        "auth.refresh",
        context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
            }));
});

builder.Services.AddExceptionHandler<ProjectPlanner.Api.Responses.ProjectExceptionHandler>();
builder.Services.AddExceptionHandler<ProjectPlanner.Api.Responses.TaskExceptionHandler>();
builder.Services.AddExceptionHandler<ProjectPlanner.Api.Responses.TeamMemberExceptionHandler>();
builder.Services.AddExceptionHandler<ProjectPlanner.Api.Responses.NotificationExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

await IdentitySeeder.SeedAsync(app.Services);

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAntiforgery();
app.UseRateLimiter();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

if (args.Contains("create-admin"))
{
    var email = string.Empty;
    var userId = string.Empty;
    var passwordFile = string.Empty;

    for (var index = 1; index < args.Length; index++)
    {
        if (args[index] == "--email" && index + 1 < args.Length)
        {
            email = args[index + 1];
        }

        if (args[index] == "--user-id" && index + 1 < args.Length)
        {
            userId = args[index + 1];
        }

        if (args[index] == "--password-file" && index + 1 < args.Length)
        {
            passwordFile = args[index + 1];
        }
    }

    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(passwordFile))
    {
        throw new InvalidOperationException(
            "Usage: create-admin --user-id <uniqueId> --email <email> --password-file <path>");
    }

    var password = File.ReadAllText(passwordFile).Trim();
    await CreateAdminCommand.RunAsync(app.Services, userId, email, password);
}
else
{
    app.Run();
}

/// <summary>Penanda untuk integration test (WebApplicationFactory).</summary>
public partial class Program
{
}
