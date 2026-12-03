namespace ProjectPlanner.Contracts.Auth;

/// <summary>
/// Token antiforgery untuk permintaan yang memakai cookie (refresh, logout).
/// Klien menyimpannya di memori dan mengirimkannya pada header
/// <c>X-CSRF-TOKEN</c>.
/// </summary>
public sealed record AntiforgeryResponse
{
    public string RequestToken { get; set; } = string.Empty;
}
