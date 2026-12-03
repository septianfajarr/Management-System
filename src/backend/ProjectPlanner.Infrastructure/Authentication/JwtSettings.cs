namespace ProjectPlanner.Infrastructure.Authentication;

/// <summary>
/// Konfigurasi JWT dan refresh token. Signing key disarankan dari environment
/// / user-secrets; hanya development yang memakai fallback lokal.
/// </summary>
public sealed class JwtSettings
{
    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenLifetimeMinutes { get; set; } = 15;

    public int RefreshTokenLifetimeDays { get; set; } = 30;
}
