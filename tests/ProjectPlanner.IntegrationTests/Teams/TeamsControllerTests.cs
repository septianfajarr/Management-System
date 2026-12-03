using System.Net;
using System.Text;
using System.Text.Json;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Contracts.Teams;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Teams;

/// <summary>Integration test Team Management + membership.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class TeamsControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ProjectPlannerApiFactory _factory;

    public TeamsControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/teams");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsAdministrator_ReturnsCreated_AndDuplicateNameConflict()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "team-admin", GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        using var create = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/teams", token);
        var uniqueName = "Platform-" + Guid.NewGuid().ToString("N")[..8];
        create.Content = Json(new CreateTeamRequest { Name = uniqueName, Description = "Tim platform" });
        using var response = await client.SendAsync(create);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.GetProperty("success").GetBoolean());
        Assert.Equal("team.created", body.GetProperty("code").GetString());
        Assert.Equal(uniqueName, body.GetProperty("data").GetProperty("name").GetString());

        // duplicate name (case-insensitive) -> 409
        using var dup = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/teams", token);
        dup.Content = Json(new CreateTeamRequest { Name = uniqueName.ToLowerInvariant() });
        using var dupResponse = await client.SendAsync(dup);
        Assert.Equal(HttpStatusCode.Conflict, dupResponse.StatusCode);
        var dupBody = await TestData.ReadJsonAsync(dupResponse);
        Assert.Equal("team.name.conflict", dupBody.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Create_WithoutTeamManage_ReturnsForbidden()
    {
        var member = await TestData.CreateUserAsync(_factory.Services, "team-member", GlobalRoles.Member);
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, member);

        using var create = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/teams", token);
        create.Content = Json(new CreateTeamRequest { Name = "Tim X" });
        using var response = await client.SendAsync(create);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithEmptyName_ReturnsValidationFailed()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "team-validate-admin", GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        using var create = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/teams", token);
        create.Content = Json(new CreateTeamRequest { Name = "   " });
        using var response = await client.SendAsync(create);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Members_Add_List_Remove_AndUnknownTeamNotFound()
    {
        var administrator = await TestData.CreateUserAsync(_factory.Services, "team-mem-admin", GlobalRoles.Administrator);
        var member = await TestData.CreateUserAsync(_factory.Services, "team-mem-user", GlobalRoles.Member);
        using var client = _factory.CreateClient();
        var token = await TestData.LoginAsync(_factory.Services, administrator);

        // create team
        using var create = TestData.CreateAuthorizedRequest(HttpMethod.Post, "/api/teams", token);
        create.Content = Json(new CreateTeamRequest { Name = "Team " + Guid.NewGuid().ToString("N")[..8] });
        using var createResponse = await client.SendAsync(create);
        var teamId = Guid.Parse((await TestData.ReadJsonAsync(createResponse)).GetProperty("data").GetProperty("id").GetString()!);

        // add member
        using var add = TestData.CreateAuthorizedRequest(HttpMethod.Post, $"/api/teams/{teamId}/members", token);
        add.Content = Json(new AddTeamMemberRequest { UserId = member.Id, TeamRole = "Lead" });
        using var addResponse = await client.SendAsync(add);
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        var addBody = await TestData.ReadJsonAsync(addResponse);
        Assert.Equal("Lead", addBody.GetProperty("data").GetProperty("teamRole").GetString());

        // list members
        using var list = await client.SendAsync(TestData.CreateAuthorizedRequest(HttpMethod.Get, $"/api/teams/{teamId}/members", token));
        var listBody = await TestData.ReadJsonAsync(list);
        Assert.Contains(listBody.GetProperty("data").EnumerateArray(), m => m.GetProperty("userId").GetGuid() == member.Id);

        // remove member
        using var remove = TestData.CreateAuthorizedRequest(HttpMethod.Delete, $"/api/teams/{teamId}/members/{member.Id}", token);
        using var removeResponse = await client.SendAsync(remove);
        Assert.Equal(HttpStatusCode.NoContent, removeResponse.StatusCode);

        // unknown team -> 404
        using var notFound = await client.SendAsync(TestData.CreateAuthorizedRequest(HttpMethod.Get, $"/api/teams/{Guid.NewGuid()}", token));
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        var nfBody = await TestData.ReadJsonAsync(notFound);
        Assert.Equal("team.not_found", nfBody.GetProperty("code").GetString());
    }

    private static StringContent Json<T>(T value)
        => new(JsonSerializer.Serialize(value, SerializerOptions), Encoding.UTF8, "application/json");
}
