using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ProjectPlanner.Application.Authentication;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Authentication;

/// <summary>
/// Implementasi use case autentikasi: login, rotasi refresh token, logout, dan
/// pembacaan data user. Credential check dilakukan lewat Identity user store.
/// </summary>
public sealed class AuthenticationService : IAuthService
{
    private const string RevokedReasonLogout = "Logout";
    private const string RevokedReasonRotated = "Rotated";
    private const string RevokedReasonReuseDetected = "ReuseDetected";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IApplicationDbContext _context;
    private readonly JwtSettings _jwtSettings;
    private readonly TimeProvider _timeProvider;

    public AuthenticationService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ITokenService tokenService,
        IRefreshTokenService refreshTokenService,
        IApplicationDbContext context,
        IOptions<JwtSettings> jwtOptions,
        TimeProvider timeProvider)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _tokenService = tokenService;
        _refreshTokenService = refreshTokenService;
        _context = context;
        _jwtSettings = jwtOptions.Value;
        _timeProvider = timeProvider;
    }

    public async Task<LoginResult> LoginAsync(
        string userId,
        string? email,
        string password,
        string ipAddress,
        CancellationToken cancellationToken)
    {
        var user = string.IsNullOrWhiteSpace(userId)
            ? await _userManager.FindByEmailAsync(email ?? string.Empty)
            : await _userManager.FindByNameAsync(userId);

        var passwordValid = user is not null &&
            await _userManager.CheckPasswordAsync(user, password);

        if (!passwordValid)
        {
            throw new AuthenticationException(
                AuthenticationErrorCodes.CredentialsInvalid,
                "Email atau password tidak valid.");
        }

        if (!user!.IsActive)
        {
            throw new AuthenticationException(
                AuthenticationErrorCodes.AccountInactive,
                "Akun tidak aktif.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsAsync(roles);
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var expiresAtUtc = now.AddMinutes(_jwtSettings.AccessTokenLifetimeMinutes);
        var accessToken = _tokenService.GenerateAccessToken(
            user.Id,
            user.SecurityStamp ?? string.Empty,
            roles,
            permissions,
            expiresAtUtc);

        var refreshToken = _tokenService.GenerateRefreshToken();
        var tokenHash = ComputeTokenHash(refreshToken);

        await _refreshTokenService.CreateAsync(
            userId: user.Id,
            tokenHash: tokenHash,
            expiresAtUtc: now.AddDays(_jwtSettings.RefreshTokenLifetimeDays),
            deviceInfo: null,
            ipAddress: ParseIpAddress(ipAddress),
            cancellationToken: cancellationToken);

        return new LoginResult(
            AccessToken: accessToken,
            ExpiresAt: expiresAtUtc,
            User: new AuthenticatedUser(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                roles.ToList(),
                permissions),
            RefreshToken: refreshToken);
    }

    public async Task<RefreshResult> RefreshAsync(
        string refreshToken,
        string ipAddress,
        CancellationToken cancellationToken)
    {
        var tokenHash = ComputeTokenHash(refreshToken);
        var token = await _refreshTokenService.FindByHashAsync(tokenHash, cancellationToken);

        if (token is null)
        {
            throw new AuthenticationException(
                AuthenticationErrorCodes.RefreshReuseDetected,
                "Refresh token tidak ditemukan.");
        }

        if (token.RevokedAt is not null)
        {
            await _refreshTokenService.RevokeAllForUserAsync(
                token.UserId,
                RevokedReasonReuseDetected,
                cancellationToken);
            await LogAuditAsync(
                token.UserId,
                "auth.refresh.reuse_detected",
                outcome: "Failure",
                cancellationToken: cancellationToken);

            throw new AuthenticationException(
                AuthenticationErrorCodes.RefreshReuseDetected,
                "Reuse refresh token terdeteksi.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (token.ExpiresAt.UtcDateTime <= now)
        {
            throw new AuthenticationException(
                AuthenticationErrorCodes.TokenExpired,
                "Refresh token kadaluarsa.");
        }

        var newRefreshToken = _tokenService.GenerateRefreshToken();
        var newTokenHash = ComputeTokenHash(newRefreshToken);

        await _refreshTokenService.RevokeAsync(
            token,
            RevokedReasonRotated,
            newTokenHash,
            cancellationToken);
        await _refreshTokenService.CreateAsync(
            token.UserId,
            newTokenHash,
            now.AddDays(_jwtSettings.RefreshTokenLifetimeDays),
            token.DeviceInfo,
            ParseIpAddress(ipAddress),
            cancellationToken);

        var user = _userManager.Users
            .FirstOrDefault(candidate => candidate.Id == token.UserId);
        if (user is null || !user.IsActive)
        {
            throw new AuthenticationException(
                AuthenticationErrorCodes.AccountInactive,
                "Akun tidak aktif.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsAsync(roles);
        var expiresAtUtc = now.AddMinutes(_jwtSettings.AccessTokenLifetimeMinutes);
        var accessToken = _tokenService.GenerateAccessToken(
            user.Id,
            user.SecurityStamp ?? string.Empty,
            roles,
            permissions,
            expiresAtUtc);

        return new RefreshResult(
            AccessToken: accessToken,
            ExpiresAt: expiresAtUtc,
            RefreshToken: newRefreshToken);
    }

    public async Task LogoutAsync(
        string refreshTokenHash,
        CancellationToken cancellationToken)
    {
        var token = await _refreshTokenService.FindByHashAsync(refreshTokenHash, cancellationToken);

        if (token is null)
        {
            // Idempotent: token sudah tidak ada atau sudah dicabut.
            return;
        }

        await _refreshTokenService.RevokeAsync(
            token,
            RevokedReasonLogout,
            replacedByTokenHash: null,
            cancellationToken);
    }

    public async Task<AuthenticatedUser> GetMeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = _userManager.Users
            .FirstOrDefault(candidate => candidate.Id == userId);

        if (user is null || !user.IsActive)
        {
            throw new AuthenticationException(
                AuthenticationErrorCodes.AccountInactive,
                "Akun tidak aktif.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsAsync(roles);

        return new AuthenticatedUser(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            roles.ToList(),
            permissions);
    }

    private async Task<IReadOnlyList<string>> GetPermissionsAsync(IEnumerable<string> roles)
    {
        var permissions = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var roleName in roles)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                continue;
            }

            var claims = await _roleManager.GetClaimsAsync(role);
            foreach (var claim in claims)
            {
                if (string.Equals(claim.Type, Permissions.ClaimType, StringComparison.Ordinal))
                {
                    permissions.Add(claim.Value);
                }
            }
        }

        return permissions.ToList();
    }

    private async Task LogAuditAsync(
        Guid actorUserId,
        string action,
        string outcome,
        CancellationToken cancellationToken)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            Action = action,
            Outcome = outcome,
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime,
        });

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static string ComputeTokenHash(string refreshToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static IPAddress? ParseIpAddress(string? ipAddress)
    {
        return IPAddress.TryParse(ipAddress, out var address) ? address : null;
    }
}
