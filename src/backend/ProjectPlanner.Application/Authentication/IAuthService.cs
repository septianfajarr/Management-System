namespace ProjectPlanner.Application.Authentication;

/// <summary>
/// Use case autentikasi: login, rotasi refresh token, logout, dan data user.
/// Implementasi berada di Infrastructure karena menyelesaikan Identity user
/// store, token signing, dan penyimpanan refresh token.
/// </summary>
public interface IAuthService
{
    Task<LoginResult> LoginAsync(
        string userId,
        string? email,
        string password,
        string ipAddress,
        CancellationToken cancellationToken);

    Task<RefreshResult> RefreshAsync(string refreshToken, string ipAddress, CancellationToken cancellationToken);

    Task LogoutAsync(string refreshTokenHash, CancellationToken cancellationToken);

    Task<AuthenticatedUser> GetMeAsync(Guid userId, CancellationToken cancellationToken);
}
