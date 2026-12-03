using Microsoft.AspNetCore.Identity;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Api.Commands;

/// <summary>
/// CLI pembuatan akun administrator pertama untuk environment lokal:
/// <c>dotnet run --project src/backend/ProjectPlanner.Api -- create-admin --user-id &lt;uniqueId&gt; --email &lt;email&gt; --password-file &lt;path&gt;</c>.
/// Password dibaca dari file agar tidak tersimpan di history shell.
/// </summary>
public static class CreateAdminCommand
{
    public static async Task RunAsync(
        IServiceProvider services,
        string userId,
        string email,
        string password)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        var user = new ApplicationUser
        {
            UserName = userId,
            NormalizedUserName = userId.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = "Administrator",
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Gagal membuat akun administrator: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, GlobalRoles.Administrator);
        if (!roleResult.Succeeded)
        {
            var errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Gagal menambahkan akun ke role administrator: {errors}");
        }
    }
}
