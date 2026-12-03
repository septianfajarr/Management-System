using ProjectPlanner.Domain.Entities;

namespace ProjectPlanner.Application.Authentication;

/// <summary>
/// Penyimpanan refresh token: hash token (SHA-256, hex), status rotasi, dan
/// deteksi reuse dengan membatalkan seluruh rantai token user.
/// </summary>
public interface IRefreshTokenService
{
    Task<UserRefreshToken> CreateAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        string? deviceInfo,
        System.Net.IPAddress? ipAddress,
        CancellationToken cancellationToken);

    Task<UserRefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task RevokeAsync(
        UserRefreshToken token,
        string revokedReason,
        string? replacedByTokenHash,
        CancellationToken cancellationToken);

    Task RevokeAllForUserAsync(Guid userId, string revokedReason, CancellationToken cancellationToken);
}
