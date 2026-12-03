using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Authentication;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Domain.Entities;

namespace ProjectPlanner.Infrastructure.Authentication;

/// <summary>
/// Implementasi penyimpanan refresh token: hash token, status rotasi, dan
/// deteksi reuse dengan membatalkan seluruh rantai token milik user.
/// </summary>
public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly IApplicationDbContext _context;

    public RefreshTokenService(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserRefreshToken> CreateAsync(
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        string? deviceInfo,
        System.Net.IPAddress? ipAddress,
        CancellationToken cancellationToken)
    {
        var token = new UserRefreshToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAtUtc,
            CreatedAt = _context.TimeProvider.GetUtcNow().UtcDateTime,
            DeviceInfo = deviceInfo,
            IpAddress = ipAddress,
        };

        _context.UserRefreshTokens.Add(token);
        await _context.SaveChangesAsync(cancellationToken);

        return token;
    }

    public async Task<UserRefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        return await _context.UserRefreshTokens
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
    }

    public async Task RevokeAsync(
        UserRefreshToken token,
        string revokedReason,
        string? replacedByTokenHash,
        CancellationToken cancellationToken)
    {
        token.RevokedAt = _context.TimeProvider.GetUtcNow().UtcDateTime;
        token.RevokedReason = revokedReason;
        token.ReplacedByTokenHash = replacedByTokenHash;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllForUserAsync(Guid userId, string revokedReason, CancellationToken cancellationToken)
    {
        var now = _context.TimeProvider.GetUtcNow().UtcDateTime;

        var tokens = await _context.UserRefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAt = now;
            token.RevokedReason = revokedReason;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
