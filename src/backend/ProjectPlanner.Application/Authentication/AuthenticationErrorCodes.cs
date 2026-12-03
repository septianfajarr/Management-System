namespace ProjectPlanner.Application.Authentication;

/// <summary>
/// Kode error auth yang konsisten dengan <c>docs/API.md</c> dan <c>docs/SECURITY.md</c>.
/// Pola: <c>&lt;modul&gt;.&lt;entity&gt;.&lt;alasan&gt;</c>.
/// </summary>
public static class AuthenticationErrorCodes
{
    public const string CredentialsInvalid = "auth.credentials.invalid";
    public const string AccountInactive = "auth.account.inactive";
    public const string TokenExpired = "auth.token.expired";
    public const string RefreshReuseDetected = "auth.refresh.reuse_detected";
}
