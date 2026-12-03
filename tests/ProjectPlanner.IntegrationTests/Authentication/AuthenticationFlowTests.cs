using System.Net;
using System.Net.Http.Json;
using ProjectPlanner.Contracts.Auth;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;
using ProjectPlanner.IntegrationTests.Support;

namespace ProjectPlanner.IntegrationTests.Authentication;

/// <summary>
/// Alur autentikasi end-to-end lewat HTTP: penerbitan token antiforgery,
/// rotasi refresh token, logout, dan header CORS untuk frontend.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class AuthenticationFlowTests : IClassFixture<ProjectPlannerApiFactory>
{
    private const string AntiforgeryHeader = "X-CSRF-TOKEN";
    private const string FrontendOrigin = "http://localhost:5083";

    private readonly ProjectPlannerApiFactory _factory;

    public AuthenticationFlowTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Antiforgery_Endpoint_ReturnsRequestToken()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/api/auth/antiforgery");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("auth.antiforgery", body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            body.GetProperty("data").GetProperty("requestToken").GetString()));
    }

    [Fact]
    public async Task Refresh_WithCookieAndAntiforgeryToken_ReturnsNewAccessToken()
    {
        using var client = _factory.CreateClient();
        var login = await LoginOverHttpAsync(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add(AntiforgeryHeader, login.AntiforgeryToken);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        var data = body.GetProperty("data");
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("antiforgeryToken").GetString()));
        Assert.NotEqual(login.AntiforgeryToken, data.GetProperty("antiforgeryToken").GetString());
    }

    [Fact]
    public async Task Refresh_WithoutAntiforgeryHeader_ReturnsValidationFailed()
    {
        using var client = _factory.CreateClient();
        await LoginOverHttpAsync(client);

        using var response = await client.PostAsync("/api/auth/refresh", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Logout_WithAntiforgeryToken_RevokesRefreshToken()
    {
        using var client = _factory.CreateClient();
        var login = await LoginOverHttpAsync(client);

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        logoutRequest.Headers.Add(AntiforgeryHeader, login.AntiforgeryToken);
        using var logoutResponse = await client.SendAsync(logoutRequest);

        var logoutBody = await logoutResponse.Content.ReadAsStringAsync();
        Assert.True(logoutResponse.StatusCode == HttpStatusCode.OK, logoutBody);

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshRequest.Headers.Add(AntiforgeryHeader, login.AntiforgeryToken);
        using var refreshResponse = await client.SendAsync(refreshRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task Restore_WithOnlyRefreshCookie_ReturnsAccessTokenAndCurrentUser()
    {
        var user = await TestData.CreateUserAsync(_factory.Services, "auth-restore");
        using var client = _factory.CreateClient();

        using var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserId = user.UserName ?? user.Email ?? string.Empty, Password = TestData.Password });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        // Simulasikan reload halaman: access token hilang, cookie refresh tetap ada.
        using var antiforgeryResponse = await client.GetAsync("/api/auth/antiforgery");
        var antiforgeryBody = await TestData.ReadJsonAsync(antiforgeryResponse);
        var antiforgeryToken = antiforgeryBody
            .GetProperty("data")
            .GetProperty("requestToken")
            .GetString();

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshRequest.Headers.Add(AntiforgeryHeader, antiforgeryToken);
        using var refreshResponse = await client.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var refreshBody = await TestData.ReadJsonAsync(refreshResponse);
        var accessToken = refreshBody.GetProperty("data").GetProperty("accessToken").GetString();

        using var meRequest = TestData.CreateAuthorizedRequest(
            HttpMethod.Get,
            "/api/auth/me",
            accessToken ?? string.Empty);
        using var meResponse = await client.SendAsync(meRequest);

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);

        var meBody = await TestData.ReadJsonAsync(meResponse);
        Assert.Equal(
            user.Email,
            meBody.GetProperty("data").GetProperty("user").GetProperty("email").GetString());
    }

    [Fact]
    public async Task Preflight_FromFrontendOrigin_AllowsCredentials()
    {
        using var client = _factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/refresh");
        request.Headers.Add("Origin", FrontendOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", AntiforgeryHeader);
        using var response = await client.SendAsync(request);

        Assert.True(
            response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.OK,
            $"Status preflight tidak terduga: {(int)response.StatusCode}");

        Assert.Equal(
            FrontendOrigin,
            response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal(
            "true",
            response.Headers.GetValues("Access-Control-Allow-Credentials").Single());

        var allowedHeaders = response.Headers
            .GetValues("Access-Control-Allow-Headers")
            .Single()
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains(AntiforgeryHeader, allowedHeaders, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Preflight_FromUnknownOrigin_DoesNotReturnAllowOrigin()
    {
        using var client = _factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/refresh");
        request.Headers.Add("Origin", "http://evil.example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        using var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private async Task<LoginResponse> LoginOverHttpAsync(HttpClient client)
    {
        var user = await TestData.CreateUserAsync(_factory.Services, "auth-flow");

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserId = user.UserName ?? user.Email ?? string.Empty, Password = TestData.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await TestData.ReadJsonAsync(response);
        var data = body.GetProperty("data");

        return new LoginResponse
        {
            AccessToken = data.GetProperty("accessToken").GetString() ?? string.Empty,
            ExpiresAt = data.GetProperty("expiresAt").GetDateTimeOffset(),
            AntiforgeryToken = data.GetProperty("antiforgeryToken").GetString() ?? string.Empty,
        };
    }
}
