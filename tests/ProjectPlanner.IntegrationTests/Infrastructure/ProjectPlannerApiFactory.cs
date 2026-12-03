using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.IntegrationTests.Database;

namespace ProjectPlanner.IntegrationTests.Infrastructure;

/// <summary>
/// WebApplicationFactory untuk seluruh integration test: memakai database
/// PostgreSQL sementara dari <see cref="PostgreSqlFixture"/>, environment
/// development, dan mendaftarkan endpoint uji otorisasi yang hanya ada di
/// assembly test.
/// </summary>
public sealed class ProjectPlannerApiFactory : WebApplicationFactory<Program>
{
    private readonly PostgreSqlFixture _fixture;

    public ProjectPlannerApiFactory(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", _fixture.DatabaseConnectionString);

        builder.ConfigureServices(services =>
        {
            services
                .AddControllers()
                .AddApplicationPart(typeof(Support.TestAuthorizationController).Assembly);
        });
    }
}
