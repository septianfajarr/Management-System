using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProjectPlanner.Api.Cors;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Authentication;
using ProjectPlanner.Contracts.Auth;

namespace ProjectPlanner.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableCors(CorsRegistration.FrontendAuthPolicy)]
public sealed class AuthController : ControllerBase
{
    private const string RefreshTokenCookieName = "refreshToken";
    private const string AuthRateLimitPolicyLogin = "auth.login";
    private const string AuthRateLimitPolicyRefresh = "auth.refresh";

    private readonly IAuthService _authService;
    private readonly IAntiforgery _antiforgery;
    private readonly IHostEnvironment _environment;

    public AuthController(IAuthService authService, IAntiforgery antiforgery, IHostEnvironment environment)
    {
        _authService = authService;
        _antiforgery = antiforgery;
        _environment = environment;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitPolicyLogin)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var ipAddress = ResolveIpAddress();

        try
        {
            var result = await _authService.LoginAsync(
                request.UserId,
                request.Email,
                request.Password,
                ipAddress,
                cancellationToken);

            Response.Cookies.Append(
                RefreshTokenCookieName,
                result.RefreshToken,
                CreateRefreshCookieOptions());

            var antiforgeryToken = StoreAntiforgeryToken();

            return Ok(
                ApiEnvelopeFactory.Success(
                    "auth.login",
                    "Login berhasil",
                    new LoginResponse
                    {
                        AccessToken = result.AccessToken,
                        ExpiresAt = result.ExpiresAt,
                        AntiforgeryToken = antiforgeryToken,
                        User = new UserSummary
                        {
                            Id = result.User.Id,
                            FullName = result.User.FullName,
                            Email = result.User.Email,
                            Roles = result.User.Roles,
                            Permissions = result.User.Permissions,
                        },
                    }));
        }
        catch (AuthenticationException exception)
        {
            return CreateAuthErrorProblem(
                exception.ErrorCode,
                exception.Message,
                StatusCodes.Status401Unauthorized);
        }
    }

    [HttpGet("antiforgery")]
    [AllowAnonymous]
    public IActionResult Antiforgery()
    {
        var requestToken = StoreAntiforgeryToken();

        return Ok(
            ApiEnvelopeFactory.Success(
                "auth.antiforgery",
                "Token antiforgery diterbitkan",
                new AntiforgeryResponse { RequestToken = requestToken }));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitPolicyRefresh)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[RefreshTokenCookieName];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return CreateAuthErrorProblem(
                AuthenticationErrorCodes.CredentialsInvalid,
                "Refresh token tidak ditemukan.",
                StatusCodes.Status401Unauthorized);
        }

        if (!await _antiforgery.IsRequestValidAsync(HttpContext))
        {
            return CreateAuthErrorProblem(
                "validation.failed",
                "Antiforgery token tidak valid.",
                StatusCodes.Status400BadRequest);
        }

        try
        {
            var ipAddress = ResolveIpAddress();
            var result = await _authService.RefreshAsync(refreshToken, ipAddress, cancellationToken);

            Response.Cookies.Append(
                RefreshTokenCookieName,
                result.RefreshToken,
                CreateRefreshCookieOptions());

            var antiforgeryToken = StoreAntiforgeryToken();

            return Ok(
                ApiEnvelopeFactory.Success(
                    "auth.refresh",
                    "Token akses berhasil diperbarui",
                    new RefreshResponse
                    {
                        AccessToken = result.AccessToken,
                        ExpiresAt = result.ExpiresAt,
                        AntiforgeryToken = antiforgeryToken,
                    }));
        }
        catch (AuthenticationException exception)
        {
            return CreateAuthErrorProblem(
                exception.ErrorCode,
                exception.Message,
                StatusCodes.Status401Unauthorized);
        }
    }

    /// <summary>
    /// Mengakhiri sesi dengan mencabut refresh token dari cookie HttpOnly.
    /// Endpoint tidak memerlukan access token agar token antiforgery yang
    /// diterbitkan saat login (request anonim) tetap dapat divalidasi; token
    /// itu dan cookie refresh sudah cukup untuk mencegah CSRF.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!await _antiforgery.IsRequestValidAsync(HttpContext))
        {
            return CreateAuthErrorProblem(
                "validation.failed",
                "Antiforgery token tidak valid.",
                StatusCodes.Status400BadRequest);
        }

        var refreshToken = Request.Cookies[RefreshTokenCookieName];

        try
        {
            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                var tokenHash = Convert.ToHexString(
                        System.Security.Cryptography.SHA256.HashData(
                            System.Text.Encoding.UTF8.GetBytes(refreshToken)))
                    .ToLowerInvariant();

                await _authService.LogoutAsync(tokenHash, cancellationToken);
            }
        }
        catch (AuthenticationException exception)
        {
            return CreateAuthErrorProblem(
                exception.ErrorCode,
                exception.Message,
                StatusCodes.Status401Unauthorized);
        }

        Response.Cookies.Delete(RefreshTokenCookieName, CreateRefreshCookieOptions());

        return Ok(
            ApiEnvelopeFactory.Success<object?>(
                "auth.logout",
                "Logout berhasil",
                null));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var user = await _authService.GetMeAsync(userId, cancellationToken);

            return Ok(
                ApiEnvelopeFactory.Success(
                    "auth.me",
                    "Data user berhasil diambil",
                    new MeResponse
                    {
                        User = new UserSummary
                        {
                            Id = user.Id,
                            FullName = user.FullName,
                            Email = user.Email,
                            Roles = user.Roles,
                            Permissions = user.Permissions,
                        },
                    }));
        }
        catch (AuthenticationException exception)
        {
            return CreateAuthErrorProblem(
                exception.ErrorCode,
                exception.Message,
                StatusCodes.Status401Unauthorized);
        }
    }

    private CookieOptions CreateRefreshCookieOptions()
    {
        return new CookieOptions
        {
            Path = "/api/auth",
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = !_environment.IsDevelopment(),
            Expires = DateTimeOffset.UtcNow.AddDays(30),
        };
    }

    /// <summary>
    /// Menerbitkan pasangan token antiforgery: cookie HttpOnly disimpan oleh
    /// browser, sedangkan request token dikembalikan ke klien untuk dikirim
    /// pada header <c>X-CSRF-TOKEN</c>. Pola double-submit ini tetap bekerja
    /// meskipun frontend berada pada origin berbeda (cookie tidak perlu dibaca
    /// JavaScript).
    /// </summary>
    private string StoreAntiforgeryToken()
    {
        var antiforgeryTokenSet = _antiforgery.GetAndStoreTokens(HttpContext);
        return antiforgeryTokenSet.RequestToken ?? string.Empty;
    }

    private string ResolveIpAddress()
    {
        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.Parse(value ?? Guid.Empty.ToString());
    }

    private IActionResult CreateAuthErrorProblem(
        string errorCode,
        string message,
        int statusCode)
    {
        return new ObjectResult(
            ApiProblemDetailsFactory.Create(
                code: errorCode,
                message: message,
                statusCode: statusCode,
                traceId: HttpContext.TraceIdentifier))
        { StatusCode = statusCode };
    }
}
