using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authentication;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Domain.Enums;
using ProjectPlanner.Infrastructure.Identity;
using ProjectPlanner.Infrastructure.Persistence;

namespace ProjectPlanner.IntegrationTests.Support;

/// <summary>
/// Pembuat data uji bersama: user, login, proyek, dan keanggotaan proyek.
/// </summary>
public static class TestData
{
    public const string Password = "P@ssw0rd!23";

    public static async Task<ApplicationUser> CreateUserAsync(
        IServiceProvider services,
        string label,
        string? roleName = null)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var suffix = Guid.CreateVersion7().ToString("N");
        var userId = $"user-{suffix}";
        var email = $"{label}-{suffix}@example.com";

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = userId,
            NormalizedUserName = userId.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = label,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
        };

        var createResult = await userManager.CreateAsync(user, Password);
        Assert.True(createResult.Succeeded, string.Join("; ", createResult.Errors.Select(error => error.Description)));

        if (roleName is not null)
        {
            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            Assert.True(roleResult.Succeeded, string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        }

        return user;
    }

    /// <summary>
    /// Membuat access token lewat use case login yang sama dengan API, tanpa
    /// melewati rate limit HTTP agar test lain tidak saling menabrak.
    /// </summary>
    public static async Task<string> LoginAsync(IServiceProvider services, ApplicationUser user)
    {
        using var scope = services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var result = await authService.LoginAsync(
            user.UserName ?? user.Email ?? string.Empty,
            user.Email,
            Password,
            "127.0.0.1",
            CancellationToken.None);

        return result.AccessToken;
    }

    public static async Task<Project> CreateProjectAsync(
        AppDbContext context,
        Guid ownerId,
        string name = "Proyek Uji")
    {
        var now = DateTimeOffset.UtcNow;
        var project = new Project
        {
            Name = name,
            OwnerId = ownerId,
            Status = ProjectStatus.Planning,
            Priority = Priority.Medium,
            CreatedAt = now,
            UpdatedAt = now,
        };

        context.Projects.Add(project);
        await context.SaveChangesAsync();

        return project;
    }

    public static async Task AddMemberAsync(
        AppDbContext context,
        Guid projectId,
        Guid userId,
        ProjectRole role)
    {
        context.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = projectId,
            UserId = userId,
            ProjectRole = role,
            JoinedAt = DateTimeOffset.UtcNow,
        });

        await context.SaveChangesAsync();
    }

    public static HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        string url,
        string accessToken)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return request;
    }

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
