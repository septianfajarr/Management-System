using System.Net;
using System.Net.Http.Json;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Contracts.Auth;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Authentication;

[Collection(DatabaseCollection.Name)]
public sealed class AuthControllerTests : IClassFixture<ProjectPlannerApiFactory>
{
    private readonly ProjectPlannerApiFactory _factory;

    public AuthControllerTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsSuccessEnvelopeWithAccessToken()
    {
        var user = await TestData.CreateUserAsync(_factory.Services, "auth-login-success");
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserId = user.UserName ?? user.Email ?? string.Empty, Password = TestData.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.TryGetProperty("success", out var success));
        Assert.True(success.GetBoolean());
        Assert.Equal("auth.login", body.GetProperty("code").GetString());

        var data = body.GetProperty("data");
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("accessToken").GetString()));
        Assert.True(data.GetProperty("expiresAt").TryGetDateTime(out _));

        var userSummary = data.GetProperty("user");
        Assert.Equal(user.Email, userSummary.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorizedWithCredentialsInvalidError()
    {
        await TestData.CreateUserAsync(_factory.Services, "auth-login-invalid");
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserId = "auth-login-invalid", Password = "WrongPassword!23" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.False(body.TryGetProperty("success", out _));
        Assert.Equal("auth.credentials.invalid", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Login_WithInvalidPayload_ReturnsValidationFailedError()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserId = "bukan-id", Password = string.Empty });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
        Assert.True(body.TryGetProperty("errors", out var errors));
        Assert.True(errors.EnumerateObject().Any());
    }

    [Fact]
    public async Task Me_WithValidAccessToken_ReturnsCurrentUser()
    {
        var user = await TestData.CreateUserAsync(_factory.Services, "auth-me-success");
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, user);

        using var request = TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            "/api/auth/me",
            accessToken);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.True(body.TryGetProperty("success", out var success));
        Assert.True(success.GetBoolean());
        Assert.Equal(user.Email, body.GetProperty("data").GetProperty("user").GetProperty("email").GetString());
    }

    [Fact]
    public async Task Me_ForAdministrator_ReturnsAllGlobalPermissions()
    {
        var user = await TestData.CreateUserAsync(
            _factory.Services,
            "auth-me-administrator",
            GlobalRoles.Administrator);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, user);

        using var request = TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            "/api/auth/me",
            accessToken);
        using var response = await client.SendAsync(request);

        var body = await TestData.ReadJsonAsync(response);
        var permissions = body.GetProperty("data").GetProperty("user").GetProperty("permissions")
            .EnumerateArray()
            .Select(permission => permission.GetString())
            .ToList();

        Assert.Equal(
            Permissions.All.OrderBy(permission => permission, StringComparer.Ordinal),
            permissions.OrderBy(permission => permission, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Me_ForMember_ReturnsOnlyReportViewPermission()
    {
        var user = await TestData.CreateUserAsync(
            _factory.Services,
            "auth-me-member",
            GlobalRoles.Member);
        using var client = _factory.CreateClient();
        var accessToken = await TestData.LoginAsync(_factory.Services, user);

        using var request = TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            "/api/auth/me",
            accessToken);
        using var response = await client.SendAsync(request);

        var body = await TestData.ReadJsonAsync(response);
        var permissions = body.GetProperty("data").GetProperty("user").GetProperty("permissions")
            .EnumerateArray()
            .Select(permission => permission.GetString())
            .ToList();

        Assert.Equal(new[] { Permissions.ReportView }, permissions);
    }

    [Fact]
    public async Task Refresh_WithoutRefreshTokenCookie_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsync("/api/auth/refresh", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutAntiforgeryToken_ReturnsValidationFailed()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
    }
}
