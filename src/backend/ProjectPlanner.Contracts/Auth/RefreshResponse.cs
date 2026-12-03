namespace ProjectPlanner.Contracts.Auth;

public sealed record RefreshResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public string AntiforgeryToken { get; set; } = string.Empty;
}
