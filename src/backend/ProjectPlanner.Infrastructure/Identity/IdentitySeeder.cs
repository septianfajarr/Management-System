using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;

namespace ProjectPlanner.Infrastructure.Identity;

/// <summary>
/// Menyiapkan role global dan role claim permission secara idempotent.
/// Dijalankan saat startup agar otorisasi selalu memiliki data yang diperlukan
/// tanpa membuat user apa pun (user management ada di Fase 10).
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        foreach (var (roleName, permissions) in PermissionMatrix.Roles)
        {
            var role = await roleManager.FindByNameAsync(roleName);

            if (role is null)
            {
                role = new ApplicationRole { Name = roleName };
                EnsureSucceeded(await roleManager.CreateAsync(role), $"membuat role {roleName}");
            }

            var existingClaims = await roleManager.GetClaimsAsync(role);
            var existingPermissions = existingClaims
                .Where(claim => string.Equals(claim.Type, Permissions.ClaimType, StringComparison.Ordinal))
                .Select(claim => claim.Value)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var permission in permissions.Where(permission => !existingPermissions.Contains(permission)))
            {
                EnsureSucceeded(
                    await roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission)),
                    $"menambahkan permission {permission} ke role {roleName}");
            }
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Gagal {operation}: {errors}");
    }
}
