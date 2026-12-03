using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ProjectPlanner.Application.Authentication;
using ProjectPlanner.Application.Authorization;

namespace ProjectPlanner.Infrastructure.Authentication;

/// <summary>
/// Pembuatan dan validasi JWT access token (HMAC-SHA256) serta refresh token
/// berbasis 256-bit acak (opaque).
/// </summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> options)
    {
        _settings = options.Value;
    }

    public string GenerateAccessToken(
        Guid userId,
        string securityStamp,
        IEnumerable<string> roles,
        IEnumerable<string> permissions,
        DateTimeOffset expiresAtUtc)
    {
        var issuedAtUtc = DateTimeOffset.UtcNow;
        var payload = new Dictionary<string, object>
        {
            ["sub"] = userId.ToString(),
            ["nameid"] = userId.ToString(),
            ["sstamp"] = securityStamp,
            ["iat"] = issuedAtUtc.ToUnixTimeSeconds(),
            ["exp"] = expiresAtUtc.ToUnixTimeSeconds(),
            ["iss"] = _settings.Issuer,
            ["aud"] = _settings.Audience,
            [GlobalRoles.ClaimType] = roles.Distinct().ToArray(),
            [Permissions.ClaimType] = permissions.Distinct().ToArray(),
        };

        var header = Base64UrlEncode(
            Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
        var payloadPart = Base64UrlEncode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)));
        var signature = Base64UrlEncode(
            ComputeSignature($"{header}.{payloadPart}"));

        return $"{header}.{payloadPart}.{signature}";
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public bool IsValidAccessToken(
        string token,
        out Guid userId,
        out string securityStamp,
        out IEnumerable<string> roles,
        out IEnumerable<string> permissions)
    {
        userId = Guid.Empty;
        securityStamp = string.Empty;
        roles = Enumerable.Empty<string>();
        permissions = Enumerable.Empty<string>();

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            return false;
        }

        var expectedSignature = Base64UrlEncode(
            ComputeSignature($"{parts[0]}.{parts[1]}"));
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedSignature),
            Encoding.UTF8.GetBytes(parts[2])))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(Base64UrlDecode(parts[1]));
            var root = document.RootElement;

            if (!root.TryGetProperty("exp", out var exp) || !exp.TryGetInt64(out var expiresAt))
            {
                return false;
            }

            if (expiresAt <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            {
                return false;
            }

            if (!root.TryGetProperty("sub", out var sub) || sub.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            var subject = sub.GetString();
            if (string.IsNullOrWhiteSpace(subject))
            {
                return false;
            }

            userId = Guid.Parse(subject);
            securityStamp = root.TryGetProperty("sstamp", out var sstamp) && sstamp.ValueKind == JsonValueKind.String
                ? sstamp.GetString() ?? string.Empty
                : string.Empty;

            roles = ReadStringArray(root, GlobalRoles.ClaimType);
            permissions = ReadStringArray(root, Permissions.ClaimType);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static IEnumerable<string> ReadStringArray(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.Array)
        {
            return Enumerable.Empty<string>();
        }

        return element.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString() ?? string.Empty)
            .Distinct()
            .ToList();
    }

    private byte[] ComputeSignature(string data)
    {
        var keyBytes = Encoding.UTF8.GetBytes(_settings.SigningKey);
        return new HMACSHA256(keyBytes).ComputeHash(Encoding.UTF8.GetBytes(data));
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        var padding = (4 - (base64.Length % 4)) % 4;
        return Convert.FromBase64String(base64 + new string('=', padding));
    }
}
