using System.Net;
using System.Text;
using System.Text.Json;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Contracts.Projects;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Projects;

/// <summary>
/// Integration test CRUD proyek: envelope sukses, validasi request, error
/// domain <c>project.not_found</c>, dan perilaku daftar (termasuk filter
/// proyek arsip).
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ProjectsControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ProjectPlannerApiFactory _factory;

    public ProjectsControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/projects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_WithAdministrator_ReturnsSuccessEnvelope()
    {
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "projects-list-admin",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                "/api/projects?page=1&pageSize=20",
                accessToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("project.list", body.GetProperty("code").GetString());
        Assert.True(body.GetProperty("data").TryGetProperty("items", out _));
    }

    [Fact]
    public async Task Create_WithValidPayload_AsAdministrator_ReturnsCreatedEnvelopeWithProject()
    {
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "projects-create-admin",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/projects", accessToken);
        request.Content = CreateJsonContent(new CreateProjectRequest
        {
            Name = "Proyek CRUD",
            Description = "Deskripsi proyek uji",
            StartDate = new DateOnly(2026, 12, 1),
            DueDate = new DateOnly(2026, 12, 31),
            Priority = "High",
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("project.created", body.GetProperty("code").GetString());

        var data = body.GetProperty("data");
        Assert.True(Guid.TryParse(data.GetProperty("id").GetString(), out _));
        Assert.Equal("Proyek CRUD", data.GetProperty("name").GetString());
        Assert.Equal("Planning", data.GetProperty("status").GetString());
        Assert.Equal("High", data.GetProperty("priority").GetString());
        Assert.Equal(administrator.Id, data.GetProperty("ownerId").GetGuid());
    }

    [Fact]
    public async Task Create_WithEmptyName_AsAdministrator_ReturnsValidationFailed()
    {
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "projects-create-invalid",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var request = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/projects", accessToken);
        request.Content = CreateJsonContent(new CreateProjectRequest { Name = string.Empty, Priority = "Critical" });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.False(body.TryGetProperty("success", out _));
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Get_UnknownProject_AsAdministrator_ReturnsNotFound()
    {
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "projects-get-unknown",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        using var response = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                $"/api/projects/{Guid.NewGuid()}",
                accessToken));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.False(body.TryGetProperty("success", out _));
        Assert.Equal("project.not_found", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Update_ExistingProject_ReturnsUpdatedEnvelope()
    {
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "projects-update-admin",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        Guid projectId;
        using (var createRequest = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/projects", accessToken))
        {
            createRequest.Content = CreateJsonContent(new CreateProjectRequest { Name = "Proyek Sebelum Update" });

            using var createResponse = await client.SendAsync(createRequest);
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            var createBody = await TestData.ReadJsonAsync(createResponse);
            projectId = Guid.Parse(createBody.GetProperty("data").GetProperty("id").GetString()!);
        }

        using var update = TestData.CreateAuthorizedRequest(
            HttpMethod.Put,
            $"/api/projects/{projectId}",
            accessToken);
        update.Content = CreateJsonContent(new UpdateProjectRequest
        {
            Name = "Proyek Sesudah Update",
            Description = "Deskripsi baru",
            Priority = "Critical",
            Status = "Active",
        });

        using var response = await client.SendAsync(update);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("project.updated", body.GetProperty("code").GetString());
        Assert.Equal("Proyek Sesudah Update", body.GetProperty("data").GetProperty("name").GetString());
    }

    [Fact]
    public async Task Archive_ThenList_ExcludesArchivedProjectFromDefaultList()
    {
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "projects-archive-admin",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        Guid projectId;
        using (var createRequest = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/projects", accessToken))
        {
            createRequest.Content = CreateJsonContent(new CreateProjectRequest { Name = "Proyek Akan Diarsip" });

            using var createResponse = await client.SendAsync(createRequest);
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            var createBody = await TestData.ReadJsonAsync(createResponse);
            projectId = Guid.Parse(createBody.GetProperty("data").GetProperty("id").GetString()!);
        }

        using var archive = TestData.CreateAuthorizedRequest(
            HttpMethod.Post,
            $"/api/projects/{projectId}/archive",
            accessToken);
        using var archiveResponse = await client.SendAsync(archive);

        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        using var listWithArchived = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                "/api/projects?includeArchived=true",
                accessToken));
        using var listResponse = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                "/api/projects",
                accessToken));

        Assert.Equal(HttpStatusCode.OK, listWithArchived.StatusCode);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var archivedBody = await TestData.ReadJsonAsync(listWithArchived);
        var defaultBody = await TestData.ReadJsonAsync(listResponse);

        Assert.True(archivedBody.GetProperty("success").GetBoolean());
        Assert.True(defaultBody.GetProperty("success").GetBoolean());

        var archivedItems = archivedBody.GetProperty("data").GetProperty("items").EnumerateArray().ToList();
        var defaultItems = defaultBody.GetProperty("data").GetProperty("items").EnumerateArray().ToList();

        Assert.Contains(projectId.ToString(), archivedItems.Select(item => item.GetProperty("id").GetString()));
        Assert.DoesNotContain(projectId.ToString(), defaultItems.Select(item => item.GetProperty("id").GetString()));
    }

    [Fact]
    public async Task Archive_ThenRestore_ProjectReappearsInDefaultList()
    {
        var administrator = await TestData.CreateUserAsync(
            _factory.Services,
            "projects-restore-admin",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, administrator);

        Guid projectId;
        using (var createRequest = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/projects", accessToken))
        {
            createRequest.Content = CreateJsonContent(new CreateProjectRequest { Name = "Proyek Akan Dipulihkan" });

            using var createResponse = await client.SendAsync(createRequest);
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            var createBody = await TestData.ReadJsonAsync(createResponse);
            projectId = Guid.Parse(createBody.GetProperty("data").GetProperty("id").GetString()!);
        }

        using var archive = TestData.CreateAuthorizedRequest(
            HttpMethod.Post,
            $"/api/projects/{projectId}/archive",
            accessToken);
        using var archiveResponse = await client.SendAsync(archive);
        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        using var restore = TestData.CreateAuthorizedRequest(
            HttpMethod.Post,
            $"/api/projects/{projectId}/restore",
            accessToken);
        using var restoreResponse = await client.SendAsync(restore);

        Assert.Equal(HttpStatusCode.NoContent, restoreResponse.StatusCode);

        using var listResponse = await client.SendAsync(
            TestData.CreateAuthorizedRequest(
                HttpMethod.Get,
                "/api/projects",
                accessToken));

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var defaultBody = await TestData.ReadJsonAsync(listResponse);
        var defaultItems = defaultBody.GetProperty("data").GetProperty("items").EnumerateArray().ToList();

        Assert.Contains(projectId.ToString(), defaultItems.Select(item => item.GetProperty("id").GetString()));
    }

    private static StringContent CreateJsonContent<T>(T value)
        => new(
            JsonSerializer.Serialize(value, SerializerOptions),
            Encoding.UTF8,
            "application/json");
}
