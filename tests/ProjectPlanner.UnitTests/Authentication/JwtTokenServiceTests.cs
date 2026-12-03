using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Infrastructure.Authentication;

namespace ProjectPlanner.UnitTests.Authentication;

public sealed class JwtTokenServiceTests
{
    private readonly JwtTokenService _sut = new JwtTokenService(
        Microsoft.Extensions.Options.Options.Create(new JwtSettings
        {
            Issuer = "ProjectPlanner",
            Audience = "ProjectPlanner",
            SigningKey = "unit-test-signing-key-with-sufficient-length",
            AccessTokenLifetimeMinutes = 15,
            RefreshTokenLifetimeDays = 30,
        }));

    [Fact]
    public void GenerateAccessToken_WithFutureExpiry_IsValidAccessTokenReturnsTrueWithExpectedClaims()
    {
        var userId = Guid.CreateVersion7();
        var roles = new[] { GlobalRoles.ProjectManager };
        var permissions = new[] { Permissions.ProjectCreate, Permissions.ReportView };

        var token = _sut.GenerateAccessToken(
            userId,
            "security-stamp",
            roles,
            permissions,
            DateTimeOffset.UtcNow.AddMinutes(15));

        var isValid = _sut.IsValidAccessToken(
            token,
            out var tokenUserId,
            out var securityStamp,
            out var tokenRoles,
            out var tokenPermissions);

        Assert.True(isValid);
        Assert.Equal(userId, tokenUserId);
        Assert.Equal("security-stamp", securityStamp);
        Assert.Contains(GlobalRoles.ProjectManager, tokenRoles);
        Assert.Contains(Permissions.ProjectCreate, tokenPermissions);
        Assert.Contains(Permissions.ReportView, tokenPermissions);
    }

    [Fact]
    public void GenerateAccessToken_WithDuplicatePermissions_StoresEachPermissionOnce()
    {
        var permissions = new[]
        {
            Permissions.ReportView,
            Permissions.ReportView,
            Permissions.TeamManage,
        };

        var token = _sut.GenerateAccessToken(
            Guid.CreateVersion7(),
            "security-stamp",
            Array.Empty<string>(),
            permissions,
            DateTimeOffset.UtcNow.AddMinutes(15));

        var isValid = _sut.IsValidAccessToken(token, out _, out _, out _, out var tokenPermissions);

        Assert.True(isValid);
        Assert.Equal(
            new[] { Permissions.ReportView, Permissions.TeamManage },
            tokenPermissions.OrderBy(permission => permission, StringComparer.Ordinal));
    }

    [Fact]
    public void GenerateAccessToken_WithExpiredToken_IsValidAccessTokenReturnsFalse()
    {
        var token = _sut.GenerateAccessToken(
            Guid.CreateVersion7(),
            "security-stamp",
            Array.Empty<string>(),
            Array.Empty<string>(),
            DateTimeOffset.UtcNow.AddMinutes(-1));

        var isValid = _sut.IsValidAccessToken(token, out _, out _, out _, out _);

        Assert.False(isValid);
    }

    [Fact]
    public void GenerateAccessToken_WithTamperedSignature_ReturnsFalse()
    {
        var token = _sut.GenerateAccessToken(
            Guid.CreateVersion7(),
            "security-stamp",
            Array.Empty<string>(),
            Array.Empty<string>(),
            DateTimeOffset.UtcNow.AddMinutes(15));

        var parts = token.Split('.');
        var tamperedToken = $"{parts[0]}.{parts[1]}.{parts[2]}x";

        var isValid = _sut.IsValidAccessToken(tamperedToken, out _, out _, out _, out _);

        Assert.False(isValid);
    }

    [Fact]
    public void GenerateAccessToken_WithMalformedToken_ReturnsFalse()
    {
        var isValid = _sut.IsValidAccessToken("not-a-jwt", out _, out _, out _, out _);

        Assert.False(isValid);
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsUniqueOpaqueToken()
    {
        var firstToken = _sut.GenerateRefreshToken();
        var secondToken = _sut.GenerateRefreshToken();

        Assert.False(string.IsNullOrWhiteSpace(firstToken));
        Assert.NotEqual(firstToken, secondToken);
    }
}
