namespace ProjectPlanner.Application.Authentication;

/// <summary>
/// Penghasilan access token JWT untuk user yang terautentikasi.
/// Access token menyimpan security stamp agar token bisa dibatalkan dengan
/// memperbarui <c>SecurityStamp</c> user (lihat SECURITY.md) serta permission
/// global agar otorisasi tidak perlu query database setiap request.
/// </summary>
public interface ITokenService
{
    string GenerateAccessToken(
        Guid userId,
        string securityStamp,
        IEnumerable<string> roles,
        IEnumerable<string> permissions,
        DateTimeOffset expiresAtUtc);

    string GenerateRefreshToken();

    bool IsValidAccessToken(
        string token,
        out Guid userId,
        out string securityStamp,
        out IEnumerable<string> roles,
        out IEnumerable<string> permissions);
}
