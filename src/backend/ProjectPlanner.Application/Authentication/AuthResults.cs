namespace ProjectPlanner.Application.Authentication;

/// <summary>
/// Hasil login: token akses baru, user summary, dan refresh token yang baru
/// (dipakai untuk set cookie, bukan untuk ditampilkan di body).
/// </summary>
public sealed record LoginResult(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    AuthenticatedUser User,
    string RefreshToken);

/// <summary>
/// Hasil refresh: token akses baru dan refresh token baru setelah rotasi.
/// </summary>
public sealed record RefreshResult(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string RefreshToken);
