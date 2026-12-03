namespace ProjectPlanner.Contracts.Auth;

public sealed record LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; set; }

    public string AntiforgeryToken { get; set; } = string.Empty;

    public UserSummary User { get; set; } = new();
}
