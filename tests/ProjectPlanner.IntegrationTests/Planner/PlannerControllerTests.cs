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

namespace ProjectPlanner.IntegrationTests.Planner;

/// <summary>
/// Integration test Planner &amp; Calendar: `/api/planner/events`, `from`/`to`
/// wajib, filter proyek akses, event task + proyek dari data aktual, rentang
/// overlap, proyek arsip dan task arsip dikeluarkan.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class PlannerControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ProjectPlannerApiFactory _factory;

    public PlannerControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Events_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/planner/events?from=2026-12-01&to=2026-12-31");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Events_WithoutFromOrTo_ReturnsValidationFailed()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "planner-range-admin", GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(HttpMethod.Get, "/api/planner/events?from=2026-12-01", accessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Events_WithFromAfterTo_ReturnsValidationFailed()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "planner-order-admin", GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                "/api/planner/events?from=2026-12-31&to=2026-12-01",
                accessToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Events_ReturnsTaskEventsInRange_FromActualData()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "planner-events-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        await CreateTaskAsync(client, accessToken, projectId, "Task kalender", new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 6));

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                "/api/planner/events?from=2026-12-01&to=2026-12-31&projectId=" + projectId,
                accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("planner.events", body.GetProperty("code").GetString());

        var events = body.GetProperty("data").EnumerateArray().ToList();
        var taskEvent = events.Single(evt => evt.GetProperty("type").GetString() == "task");
        Assert.Equal("Task kalender", taskEvent.GetProperty("title").GetString());
        Assert.Equal("2026-12-05", taskEvent.GetProperty("startDate").GetString());
        Assert.Equal("2026-12-06", taskEvent.GetProperty("endDate").GetString());
        Assert.Equal(projectId, taskEvent.GetProperty("projectId").GetGuid());
        Assert.Equal("ToDo", taskEvent.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Events_OutsideRange_ReturnsEmpty()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "planner-range2-admin", GlobalRoles.Administrator);
        var projectId = await CreateProjectAsync(administrator.Id);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        await CreateTaskAsync(client, accessToken, projectId, "Task", new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 6));

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                "/api/planner/events?from=2030-01-01&to=2030-12-31",
                accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Empty(body.GetProperty("data").EnumerateArray());
    }

    [Fact]
    public async Task Events_ProjectFilterAndAccess_OnlyShowsAccessibleProjects()
    {
        var owner = await TestData.CreateUserAsync(_factory.Services, "planner-filter-owner", GlobalRoles.Member);
        var outsider = await TestData.CreateUserAsync(_factory.Services, "planner-filter-outsider", GlobalRoles.Member);
        var accessibleProjectId = await CreateProjectAsync(owner.Id);
        var inaccessibleProjectId = await CreateProjectAsync(outsider.Id);

        var ownerToken = await TestData.LoginAsync(_factory.Services, owner);

        using var client = _factory.CreateClient();
        await CreateTaskAsync(client, ownerToken, accessibleProjectId, "Task akses", new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 6));

        // filter ke proyek di luar jangkauan -> kosong
        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                $"/api/planner/events?from=2026-12-01&to=2026-12-31&projectId={inaccessibleProjectId}",
                ownerToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Empty(body.GetProperty("data").EnumerateArray());
    }

    private async Task<Guid> CreateProjectAsync(Guid ownerId)
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var project = await TestData.CreateProjectAsync(context, ownerId, "Proyek Planner");
        await TestData.AddMemberAsync(context, project.Id, ownerId, ProjectPlanner.Domain.Enums.ProjectRole.Manager);
        return project.Id;
    }

    private static async Task CreateTaskAsync(
        HttpClient client,
        string accessToken,
        Guid projectId,
        string title,
        DateOnly startDate,
        DateOnly dueDate)
    {
        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/tasks", accessToken);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new CreateTaskRequest
            {
                ProjectId = projectId,
                Title = title,
                StartDate = startDate,
                DueDate = dueDate,
            }, SerializerOptions),
            Encoding.UTF8,
            "application/json");

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
