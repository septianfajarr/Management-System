using System.Net;
using System.Net.Http.Json;
using ProjectPlanner.Contracts.Auth;
using ProjectPlanner.IntegrationTests.Database;
using ProjectPlanner.IntegrationTests.Infrastructure;

namespace ProjectPlanner.IntegrationTests.Authentication;

/// <summary>
/// Test rate limit endpoint <c>POST /api/auth/login</c> (polisi <c>auth.login</c>):
/// setelah 5 percobaan gagal, request berikutnya harus ditolak dengan 429.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class AuthRateLimitTests : IClassFixture<ProjectPlannerApiFactory>
{
    private readonly ProjectPlannerApiFactory _factory;

    public AuthRateLimitTests(ProjectPlannerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_WhenExceedsPermittedAttempts_Returns429TooManyRequests()
    {
        using var client = _factory.CreateClient();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/auth/login",
                new LoginRequest { UserId = $"rate-limit-{attempt}", Password = "WrongPassword!23" });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var blockedResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserId = "rate-limit-blocked", Password = "WrongPassword!23" });

        Assert.Equal(HttpStatusCode.TooManyRequests, blockedResponse.StatusCode);
    }
}
