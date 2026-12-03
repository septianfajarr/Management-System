using System.Net;
using Microsoft.Extensions.DependencyInjection;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Infrastructure.Persistence;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Reporting;

/// <summary>Integration test Reports + ProjectActivity.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class ReportsControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private readonly ProjectPlannerApiFactory _factory;

    public ReportsControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Reports_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/reports/projects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProjectsReport_ReturnsTaskCountsAndProgress_ForAccessibleProjects()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "report-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        // create tasks: one completed + one open
        using (var t1 = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", token))
        {
            t1.Content = Json(new ProjectPlanner.Contracts.Tasks.CreateTaskRequest { ProjectId = projectId, Title = "A" });
            using var r1 = await client.SendAsync(t1);
            Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
            var id = Guid.Parse((await TestData.ReadJsonAsync(r1)).GetProperty("data").GetProperty("id").GetString()!);
            using var patch = TestData.CreateAuthorizedRequest(HttpMethod.Patch, $"/api/tasks/{id}/status", token);
            patch.Content = Json(new ProjectPlanner.Contracts.Tasks.UpdateTaskStatusRequest { Status = "Completed" });
            using var rp = await client.SendAsync(patch);
            Assert.Equal(HttpStatusCode.OK, rp.StatusCode);
        }

        using (var t2 = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", token))
        {
            t2.Content = Json(new ProjectPlanner.Contracts.Tasks.CreateTaskRequest { ProjectId = projectId, Title = "B" });
            using var r2 = await client.SendAsync(t2);
            Assert.Equal(HttpStatusCode.Created, r2.StatusCode);
        }

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, $"/api/reports/projects?x={projectId}", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("report.projects", body.GetProperty("code").GetString());

        var report = body.GetProperty("data").EnumerateArray().Single(p => p.GetProperty("projectId").GetGuid() == projectId);
        Assert.Equal(2, report.GetProperty("totalTasks").GetInt32());
        Assert.Equal(1, report.GetProperty("completedTasks").GetInt32());
        Assert.Equal(1, report.GetProperty("openTasks").GetInt32());
        Assert.Equal(50, report.GetProperty("progressPercent").GetInt32());
    }

    [Fact]
    public async Task TasksReport_ReturnsPerStatusCounts()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "report2-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        using (var t = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", token))
        {
            t.Content = Json(new ProjectPlanner.Contracts.Tasks.CreateTaskRequest { ProjectId = projectId, Title = "X" });
            using var r = await client.SendAsync(t);
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        }

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, "/api/reports/tasks", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("report.tasks", body.GetProperty("code").GetString());
        var report = body.GetProperty("data").EnumerateArray().Single(p => p.GetProperty("projectId").GetGuid() == projectId);
        Assert.Equal(1, report.GetProperty("total").GetInt32());
        Assert.Equal(1, report.GetProperty("toDo").GetInt32());
        Assert.Equal(0, report.GetProperty("completed").GetInt32());
    }

    [Fact]
    public async Task ProjectActivity_ReturnsAppendOnlyList()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "activity-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.ProjectActivities.Add(new ProjectPlanner.Domain.Entities.ProjectActivity
        {
            ProjectId = projectId,
            UserId = administrator.Id,
            ActivityType = "project.created",
            EntityType = "project",
            EntityId = projectId,
            Description = "Proyek dibuat",
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await context.SaveChangesAsync();

        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, $"/api/projects/{projectId}/activities", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("project_activity.list", body.GetProperty("code").GetString());
        var activity = body.GetProperty("data").EnumerateArray().Single(a => a.GetProperty("projectId").GetGuid() == projectId);
        Assert.Equal("project.created", activity.GetProperty("activityType").GetString());
    }

    private async Task<Guid> CreateProjectAsync(Guid ownerId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var project = await TestData.CreateProjectAsync(context, ownerId, "Proyek Report");
        await TestData.AddMemberAsync(context, project.Id, ownerId, ProjectPlanner.Domain.Enums.ProjectRole.Manager);
        return project.Id;
    }

    private static System.Net.Http.StringContent Json<T>(T value)
        => new(System.Text.Json.JsonSerializer.Serialize(value, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)), System.Text.Encoding.UTF8, "application/json");
}
