using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace ProjectPlanner.Client.Services;

/// <summary>
/// Menyediakan state autentikasi untuk <c>AuthorizeView</c> dan route guard.
/// Principal dibangun dari data sesi di memori; role dan permission memakai
/// tipe claim yang sama dengan access token.
/// </summary>
public sealed class JwtAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private const string SubjectClaimType = "sub";
    private const string NameClaimType = "name";
    private const string EmailClaimType = "email";
    private const string RoleClaimType = "roles";
    private const string PermissionClaimType = "permission";

    private readonly AuthSession _session;

    public JwtAuthenticationStateProvider(AuthSession session)
    {
        _session = session;
        _session.Changed += OnSessionChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(new AuthenticationState(BuildPrincipal()));
    }

    public void Dispose()
    {
        _session.Changed -= OnSessionChanged;
    }

    private ClaimsPrincipal BuildPrincipal()
    {
        if (!_session.IsAuthenticated || _session.User is null)
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        var user = _session.User;
        var claims = new List<Claim>
        {
            new(SubjectClaimType, user.Id.ToString()),
            new(NameClaimType, user.FullName),
            new(EmailClaimType, user.Email),
        };

        claims.AddRange(user.Roles.Select(role => new Claim(RoleClaimType, role)));
        claims.AddRange(user.Permissions.Select(permission => new Claim(PermissionClaimType, permission)));

        var identity = new ClaimsIdentity(claims, "jwt", NameClaimType, RoleClaimType);

        return new ClaimsPrincipal(identity);
    }

    private void OnSessionChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}
