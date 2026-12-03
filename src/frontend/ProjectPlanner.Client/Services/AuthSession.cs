using ProjectPlanner.Contracts.Auth;

namespace ProjectPlanner.Client.Services;

/// <summary>
/// Sesi pengguna di memori. Access token tidak pernah disimpan di
/// localStorage/sessionStorage (lihat SECURITY.md).
/// </summary>
public sealed class AuthSession
{
    public UserSummary? User { get; private set; }

    public string? AccessToken { get; private set; }

    public DateTimeOffset? ExpiresAt { get; private set; }

    public string? AntiforgeryToken { get; private set; }

    public bool IsAuthenticated => User is not null && !string.IsNullOrEmpty(AccessToken);

    public event Action? Changed;

    public void SignIn(
        UserSummary user,
        string accessToken,
        DateTimeOffset expiresAt,
        string antiforgeryToken)
    {
        User = user;
        AccessToken = accessToken;
        ExpiresAt = expiresAt;
        AntiforgeryToken = antiforgeryToken;
        Changed?.Invoke();
    }

    public void UpdateTokens(
        string accessToken,
        DateTimeOffset expiresAt,
        string antiforgeryToken)
    {
        AccessToken = accessToken;
        ExpiresAt = expiresAt;
        AntiforgeryToken = antiforgeryToken;
        Changed?.Invoke();
    }

    public void UpdateUser(UserSummary user)
    {
        User = user;
        Changed?.Invoke();
    }

    public void SetAntiforgeryToken(string antiforgeryToken)
    {
        AntiforgeryToken = antiforgeryToken;
    }

    public void SignOut()
    {
        if (User is null && AccessToken is null)
        {
            return;
        }

        User = null;
        AccessToken = null;
        ExpiresAt = null;
        AntiforgeryToken = null;
        Changed?.Invoke();
    }
}
