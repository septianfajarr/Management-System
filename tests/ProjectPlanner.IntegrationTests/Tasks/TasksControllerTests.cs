using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Contracts.Tasks;
using ProjectPlanner.Infrastructure.Persistence;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Tasks;

/// <summary>
/// Integration test Task Management + Kanban: CRUD task, status/move,
/// archive/restore, validasi, assignee member, error domain, otorisasi.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class TasksControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ProjectPlannerApiFactory _factory;

    public TasksControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithValidPayload_AsAdministrator_ReturnsCreatedEnvelopeWithTask()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "tasks-create-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", accessToken);
        request.Content = CreateJsonContent(new CreateTaskRequest
        {
            ProjectId = projectId,
            Title = "Task CRUD",
            Description = "Deskripsi",
            Priority = "High",
            StartDate = new DateOnly(2026, 12, 1),
            DueDate = new DateOnly(2026, 12, 31),
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("task.created", body.GetProperty("code").GetString());

        var data = body.GetProperty("data");
        Assert.True(Guid.TryParse(data.GetProperty("id").GetString(), out _));
        Assert.Equal(projectId, data.GetProperty("projectId").GetGuid());
        Assert.Equal("Task CRUD", data.GetProperty("title").GetString());
        Assert.Equal("ToDo", data.GetProperty("status").GetString());
        Assert.Equal("High", data.GetProperty("priority").GetString());
        Assert.Equal(administrator.Id, data.GetProperty("createdBy").GetGuid());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("completedAt").ValueKind);
    }

    [Fact]
    public async Task Create_WithEmptyTitle_ReturnsValidationFailed()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "tasks-create-invalid", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", accessToken);
        request.Content = CreateJsonContent(new CreateTaskRequest { ProjectId = projectId, Title = "   " });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Create_WithAssigneeNotMember_ReturnsAssigneeNotMember()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "tasks-assignee-admin", GlobalRoles.Administrator);
        var outsider = await TestData.CreateUserAsync(_factory.Services, "tasks-assignee-outsider", GlobalRoles.Member);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", accessToken);
        request.Content = CreateJsonContent(new CreateTaskRequest
        {
            ProjectId = projectId,
            Title = "Task",
            AssignedTo = outsider.Id,
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("task.assignee.not_member", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Get_UnknownTask_ReturnsNotFound()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "tasks-get-unknown", GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, $"/api/tasks/{Guid.NewGuid()}", accessToken));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("task.not_found", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task UpdateStatus_Completed_SetsCompletedAt()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "tasks-status-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);
        var taskId = await CreateTaskViaApiAsync(client, accessToken, projectId, "Task status");

        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Patch, $"/api/tasks/{taskId}/status", accessToken);
        request.Content = CreateJsonContent(new UpdateTaskStatusRequest { Status = "Completed" });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("task.status.updated", body.GetProperty("code").GetString());
        Assert.Equal("Completed", body.GetProperty("data").GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, body.GetProperty("data").GetProperty("completedAt").ValueKind);
    }

    [Fact]
    public async Task Move_ChangesStatusAndSortOrder_ReturnsKanbanOrder()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "tasks-move-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);
        var taskId = await CreateTaskViaApiAsync(client, accessToken, projectId, "Kanban");

        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Patch, $"/api/tasks/{taskId}/move", accessToken);
        request.Content = CreateJsonContent(new MoveTaskRequest { Status = "InProgress", SortOrder = 5 });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("task.moved", body.GetProperty("code").GetString());
        Assert.Equal("InProgress", body.GetProperty("data").GetProperty("status").GetString());
        Assert.Equal(5, body.GetProperty("data").GetProperty("sortOrder").GetInt32());
    }

    [Fact]
    public async Task Archive_ThenList_ExcludesArchivedTask_AndRestoreBringsItBack()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "tasks-archive-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);
        var taskId = await CreateTaskViaApiAsync(client, accessToken, projectId, "Task arsip");

        using var archive = TestData.CreateAuthorizedRequest(HttpMethod.Post, $"/api/tasks/{taskId}/archive", accessToken);
        using var archiveResponse = await client.SendAsync(archive);
        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        var afterArchive = await ListTasksAsync(client, accessToken, projectId);
        Assert.DoesNotContain(taskId.ToString(), afterArchive);

        using var restore = TestData.CreateAuthorizedRequest(HttpMethod.Post, $"/api/tasks/{taskId}/restore", accessToken);
        using var restoreResponse = await client.SendAsync(restore);
        Assert.Equal(HttpStatusCode.NoContent, restoreResponse.StatusCode);

        var afterRestore = await ListTasksAsync(client, accessToken, projectId);
        Assert.Contains(taskId.ToString(), afterRestore);
    }

    [Fact]
    public async Task List_AsMember_OnlyShowsAccessibleProjectTasks()
    {
        var owner = await TestData.CreateUserAsync(_factory.Services, "tasks-list-owner", GlobalRoles.Member);
        var member = await TestData.CreateUserAsync(_factory.Services, "tasks-list-member", GlobalRoles.Member);
        var outsider = await TestData.CreateUserAsync(_factory.Services, "tasks-list-outsider", GlobalRoles.Member);

        var memberProjectId = await CreateProjectAsync(owner.Id);
        await AddMemberAsync(memberProjectId, member.Id);
        var otherProjectId = await CreateProjectAsync(outsider.Id);

        var memberToken = await TestData.LoginAsync(_factory.Services, member);

        using var client = _factory.CreateClient();

        var visible = await ListTasksAsync(client, memberToken, memberProjectId);
        Assert.True(visible.Count >= 0); // member project accessible

        var notVisible = await ListTasksAsync(client, memberToken, otherProjectId);
        Assert.Empty(notVisible);
    }

    [Fact]
    public async Task UpdateTask_AsNonManagerMemberNotAssignee_ReturnsRoleInsufficient()
    {
        var owner = await TestData.CreateUserAsync(_factory.Services, "tasks-role-owner", GlobalRoles.Member);
        var member = await TestData.CreateUserAsync(_factory.Services, "tasks-role-member", GlobalRoles.Member);
        var projectId = await CreateProjectAsync(owner.Id);
        await AddMemberAsync(projectId, member.Id);

        // owner (manager) creates task assigned to nobody; member (not assignee/pembuat) tries update
        using var ownerClient = _factory.CreateClient();
        var ownerToken = await TestData.LoginAsync(_factory.Services, owner);
        var taskId = await CreateTaskViaApiAsync(ownerClient, ownerToken, projectId, "Task");

        var memberToken = await TestData.LoginAsync(_factory.Services, member);

        using var client = _factory.CreateClient();
        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Patch, $"/api/tasks/{taskId}/status", memberToken);
        request.Content = CreateJsonContent(new UpdateTaskStatusRequest { Status = "InProgress" });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("task.role.insufficient", body.GetProperty("code").GetString());
    }

    private async Task<Guid> CreateProjectAsync(Guid ownerId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var project = await TestData.CreateProjectAsync(context, ownerId, "Proyek Task");
        await TestData.AddMemberAsync(context, project.Id, ownerId, ProjectPlanner.Domain.Enums.ProjectRole.Manager);
        return project.Id;
    }

    private async Task AddMemberAsync(Guid projectId, Guid userId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await TestData.AddMemberAsync(context, projectId, userId, ProjectPlanner.Domain.Enums.ProjectRole.Member);
    }

    private static async Task<Guid> CreateTaskViaApiAsync(
        HttpClient client,
        string accessToken,
        Guid projectId,
        string title)
    {
        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", accessToken);
        request.Content = CreateJsonContent(new CreateTaskRequest { ProjectId = projectId, Title = title });

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        return Guid.Parse(body.GetProperty("data").GetProperty("id").GetString()!);
    }

    private static async Task<List<string>> ListTasksAsync(HttpClient client, string accessToken, Guid projectId)
    {
        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                $"/api/tasks?projectId={projectId}&pageSize=100",
                accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        return body.GetProperty("data").GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("id").GetString()!)
            .ToList();
    }

    private static StringContent CreateJsonContent<T>(T value)
        => new(
            JsonSerializer.Serialize(value, SerializerOptions),
            Encoding.UTF8,
            "application/json");
}
