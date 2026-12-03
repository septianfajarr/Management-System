using System.Net;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Domain.Enums;
using ProjectPlanner.Infrastructure.Persistence;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Authorization;

/// <summary>
/// Menguji policy otorisasi lewat endpoint uji: 401 tanpa token, 403 saat hak
/// kurang, dan 404 saat proyek tidak boleh diketahui (IDOR).
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class AuthorizationEndpointTests : IClassFixture<ProjectPlannerApiFactory>
{
    private const string UsersEndpoint = "/api/test/authorization/users";
    private const string ForbiddenCode = "auth.forbidden";

    private readonly ProjectPlannerApiFactory _factory;

    public AuthorizationEndpointTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(UsersEndpoint);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_WithUserManagePermission_CanAccessUserManagement()
    {
        using var client = _factory.CreateClient();
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-admin-users",
            GlobalRoles.Administrator);
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, UsersEndpoint, accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Member_WithoutUserManagePermission_ReturnsForbiddenProblemDetails()
    {
        using var client = _factory.CreateClient();
        var member = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-member-users",
            GlobalRoles.Member);
        var accessToken = await TestData.LoginAsync(_factory.Services, member);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, UsersEndpoint, accessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal(ForbiddenCode, body.GetProperty("code").GetString());
        Assert.Equal(403, body.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task NonMember_ViewingProject_ReturnsNotFoundInsteadOfForbidden()
    {
        using var client = _factory.CreateClient();
        var owner = await TestData.CreateUserAsync(_factory.Services, "authz-owner-a");
        var outsider = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-outsider",
            GlobalRoles.Member);
        var project = await CreateProjectAsync(owner.Id);
        var accessToken = await TestData.LoginAsync(_factory.Services, outsider);

        using var response = await client.SendAsync(TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"/api/test/authorization/projects/{project.Id}",
            accessToken));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("project.not_found", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ProjectMember_CanViewProject()
    {
        using var client = _factory.CreateClient();
        var owner = await TestData.CreateUserAsync(_factory.Services, "authz-owner-b");
        var member = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-member-view",
            GlobalRoles.Member);
        var project = await CreateProjectAsync(owner.Id);
        await AddMemberAsync(project.Id, member.Id, ProjectRole.Member);
        var accessToken = await TestData.LoginAsync(_factory.Services, member);

        using var response = await client.SendAsync(TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"/api/test/authorization/projects/{project.Id}",
            accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProjectMember_CannotManageProject()
    {
        using var client = _factory.CreateClient();
        var owner = await TestData.CreateUserAsync(_factory.Services, "authz-owner-c");
        var member = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-member-manage",
            GlobalRoles.Member);
        var project = await CreateProjectAsync(owner.Id);
        await AddMemberAsync(project.Id, member.Id, ProjectRole.Member);
        var accessToken = await TestData.LoginAsync(_factory.Services, member);

        using var response = await client.SendAsync(TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"/api/test/authorization/projects/{project.Id}/manage",
            accessToken));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal(ForbiddenCode, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ProjectManager_CanManageProject()
    {
        using var client = _factory.CreateClient();
        var owner = await TestData.CreateUserAsync(_factory.Services, "authz-owner-d");
        var manager = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-manager",
            GlobalRoles.Member);
        var project = await CreateProjectAsync(owner.Id);
        await AddMemberAsync(project.Id, manager.Id, ProjectRole.Manager);
        var accessToken = await TestData.LoginAsync(_factory.Services, manager);

        using var response = await client.SendAsync(TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"/api/test/authorization/projects/{project.Id}/manage",
            accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_WithoutMembership_CanManageAnyProject()
    {
        using var client = _factory.CreateClient();
        var owner = await TestData.CreateUserAsync(_factory.Services, "authz-owner-e");
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-admin-project",
            GlobalRoles.Administrator);
        var project = await CreateProjectAsync(owner.Id);
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"/api/test/authorization/projects/{project.Id}/manage",
            accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GlobalProjectManagerRole_WithoutMembership_StillGetsNotFound()
    {
        using var client = _factory.CreateClient();
        var owner = await TestData.CreateUserAsync(_factory.Services, "authz-owner-f");
        var globalManager = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-global-manager",
            GlobalRoles.ProjectManager);
        var project = await CreateProjectAsync(owner.Id);
        var accessToken = await TestData.LoginAsync(_factory.Services, globalManager);

        using var response = await client.SendAsync(TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"/api/test/authorization/projects/{project.Id}",
            accessToken));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reports_RequireReportViewPermissionAndProjectAccess()
    {
        using var client = _factory.CreateClient();
        var owner = await TestData.CreateUserAsync(_factory.Services, "authz-owner-g");
        var member = await TestData.CreateUserAsync(
            _factory.Services,
            "authz-member-reports",
            GlobalRoles.Member);
        var project = await CreateProjectAsync(owner.Id);
        await AddMemberAsync(project.Id, member.Id, ProjectRole.Member);
        var accessToken = await TestData.LoginAsync(_factory.Services, member);

        using var response = await client.SendAsync(TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            $"/api/test/authorization/projects/{project.Id}/reports",
            accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Project> CreateProjectAsync(Guid ownerId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await TestData.CreateProjectAsync(context, ownerId);
    }

    private async Task AddMemberAsync(Guid projectId, Guid userId, ProjectRole role)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await TestData.AddMemberAsync(context, projectId, userId, role);
    }
}
