using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Infrastructure.Identity;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;

namespace ProjectPlanner.IntegrationTests.Authorization;

/// <summary>
/// Memastikan role global dan role claim permission benar-benar tersimpan di
/// database, serta seeder aman dijalankan berulang.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class IdentitySeederTests : IClassFixture<ProjectPlannerApiFactory>
{
    private readonly ProjectPlannerApiFactory _factory;

    public IdentitySeederTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SeededRoles_HaveExactlyThePermissionsFromTheMatrix()
    {
        using var scope = _factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        foreach (var (roleName, expectedPermissions) in PermissionMatrix.Roles)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            Assert.NotNull(role);

            var claims = await roleManager.GetClaimsAsync(role!);
            var actualPermissions = claims
                .Where(claim => string.Equals(claim.Type, Permissions.ClaimType, StringComparison.Ordinal))
                .Select(claim => claim.Value)
                .OrderBy(permission => permission, StringComparer.Ordinal)
                .ToList();

            Assert.Equal(
                expectedPermissions.OrderBy(permission => permission, StringComparer.Ordinal),
                actualPermissions);
        }
    }

    [Fact]
    public async Task RunningSeederTwice_DoesNotDuplicatePermissionClaims()
    {
        var before = await CountPermissionClaimsAsync();

        await IdentitySeeder.SeedAsync(_factory.Services);
        await IdentitySeeder.SeedAsync(_factory.Services);

        var after = await CountPermissionClaimsAsync();

        Assert.Equal(before, after);
    }

    private async Task<Dictionary<string, int>> CountPermissionClaimsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var roleName in PermissionMatrix.Roles.Keys)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            Assert.NotNull(role);

            var claims = await roleManager.GetClaimsAsync(role!);
            counts[roleName] = claims.Count(claim =>
                string.Equals(claim.Type, Permissions.ClaimType, StringComparison.Ordinal));
        }

        return counts;
    }
}
