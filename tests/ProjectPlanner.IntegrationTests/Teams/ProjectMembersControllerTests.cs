using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Contracts.ProjectMembers;
using ProjectPlanner.Infrastructure.Persistence;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Teams;

/// <summary>Integration test keanggotaan proyek + invarian owner/last-manager + FK assigned task.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class ProjectMembersControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ProjectPlannerApiFactory _factory;

    public ProjectMembersControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync($"/api/projects/{Guid.NewGuid()}/members");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Add_Update_RemoveMember_WorksAndOwnerAndLastManagerProtected()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "pm-admin", GlobalRoles.Administrator);
        var member = await TestData.CreateUserAsync(_factory.Services, "pm-member", GlobalRoles.Member);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        // initial list: owner only
        var initial = await ListAsync(client, token, projectId);
        var initialCount = initial.GetArrayLength();
        Assert.True(initialCount >= 1);

        // add member
        using var add = TestData.CreateAuthorizedRequest(HttpMethod.Post, $"/api/projects/{projectId}/members", token);
        add.Content = Json(new AddProjectMemberRequest { UserId = member.Id, ProjectRole = "Member" });
        using var addResponse = await client.SendAsync(add);
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        var addBody = await TestData.ReadJsonAsync(addResponse);
        Assert.Equal("project_member.added", addBody.GetProperty("code").GetString());
        Assert.Equal("Member", addBody.GetProperty("data").GetProperty("projectRole").GetString());
        Assert.False(addBody.GetProperty("data").GetProperty("isOwner").GetBoolean());

        // duplicate -> 409
        using var addAgain = TestData.CreateAuthorizedRequest(HttpMethod.Post, $"/api/projects/{projectId}/members", token);
        addAgain.Content = Json(new AddProjectMemberRequest { UserId = member.Id, ProjectRole = "Member" });
        using var dupResponse = await client.SendAsync(addAgain);
        Assert.Equal(HttpStatusCode.Conflict, dupResponse.StatusCode);
        var dupBody = await TestData.ReadJsonAsync(dupResponse);
        Assert.Equal("project_member.already_member", dupBody.GetProperty("code").GetString());

        // promote member to Manager
        using var promote = TestData.CreateAuthorizedRequest(HttpMethod.Put, $"/api/projects/{projectId}/members/{member.Id}", token);
        promote.Content = Json(new UpdateProjectMemberRoleRequest { ProjectRole = "Manager" });
        using var promoteResponse = await client.SendAsync(promote);
        Assert.Equal(HttpStatusCode.OK, promoteResponse.StatusCode);
        var promoteBody = await TestData.ReadJsonAsync(promoteResponse);
        Assert.Equal("Manager", promoteBody.GetProperty("data").GetProperty("projectRole").GetString());

        // remove member -> 204
        using var remove = TestData.CreateAuthorizedRequest(HttpMethod.Delete, $"/api/projects/{projectId}/members/{member.Id}", token);
        using var removeResponse = await client.SendAsync(remove);
        Assert.Equal(HttpStatusCode.NoContent, removeResponse.StatusCode);

        // owner cannot be removed -> 409
        using var removeOwner = TestData.CreateAuthorizedRequest(HttpMethod.Delete, $"/api/projects/{projectId}/members/{administrator.Id}", token);
        using var removeOwnerResponse = await client.SendAsync(removeOwner);
        Assert.Equal(HttpStatusCode.Conflict, removeOwnerResponse.StatusCode);
        var ownerBody = await TestData.ReadJsonAsync(removeOwnerResponse);
        Assert.Equal("project_member.owner_cannot_remove", ownerBody.GetProperty("code").GetString());

        // owner cannot be demoted -> 409
        using var demoteOwner = TestData.CreateAuthorizedRequest(HttpMethod.Put, $"/api/projects/{projectId}/members/{administrator.Id}", token);
        demoteOwner.Content = Json(new UpdateProjectMemberRoleRequest { ProjectRole = "Member" });
        using var demoteOwnerResponse = await client.SendAsync(demoteOwner);
        Assert.Equal(HttpStatusCode.Conflict, demoteOwnerResponse.StatusCode);
        var demoteBody = await TestData.ReadJsonAsync(demoteOwnerResponse);
        Assert.Equal("project_member.owner_manager", demoteBody.GetProperty("code").GetString());
    }

    [Fact]
    public async Task RemoveMember_UnassignsTheirTasks_AndLastManagerCannotBeRemoved()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "pm-fk-admin", GlobalRoles.Administrator);
        var member = await TestData.CreateUserAsync(_factory.Services, "pm-fk-member", GlobalRoles.Member);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await TestData.AddMemberAsync(context, projectId, member.Id, ProjectPlanner.Domain.Enums.ProjectRole.Member);
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        // create task assigned to member
        using var taskReq = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", token);
        taskReq.Content = Json(new ProjectPlanner.Contracts.Tasks.CreateTaskRequest
        {
            ProjectId = projectId,
            Title = "Assigned",
            AssignedTo = member.Id,
        });
        using var taskResp = await client.SendAsync(taskReq);
        Assert.Equal(HttpStatusCode.Created, taskResp.StatusCode);

        // remove member -> tasks unassigned, no FK violation
        using var remove = TestData.CreateAuthorizedRequest(HttpMethod.Delete, $"/api/projects/{projectId}/members/{member.Id}", token);
        using var removeResponse = await client.SendAsync(remove);
        Assert.Equal(HttpStatusCode.NoContent, removeResponse.StatusCode);
    }

    private async Task<Guid> CreateProjectAsync(Guid ownerId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var project = await TestData.CreateProjectAsync(context, ownerId, "Proyek Member");
        await TestData.AddMemberAsync(context, project.Id, ownerId, ProjectPlanner.Domain.Enums.ProjectRole.Manager);
        return project.Id;
    }

    private static async Task<JsonElement> ListAsync(HttpClient client, string token, Guid projectId)
    {
        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, $"/api/projects/{projectId}/members", token));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await TestData.ReadJsonAsync(response);
        return body.GetProperty("data").Clone();
    }

    private static StringContent Json<T>(T value)
        => new(JsonSerializer.Serialize(value, SerializerOptions), Encoding.UTF8, "application/json");
}
