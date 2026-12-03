namespace ProjectPlanner.Contracts.Auth;

public sealed record MeResponse
{
    public UserSummary User { get; set; } = new();
}
