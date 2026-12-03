namespace ProjectPlanner.Contracts.Teams;

/// <summary>Anggota tim. TeamRole `Lead`/`Member`.</summary>
public sealed record TeamMemberResponse
{
    public Guid TeamId { get; set; }

    public Guid UserId { get; set; }

    public string? UserName { get; set; }

    public string? FullName { get; set; }

    public string? Email { get; set; }

    public string TeamRole { get; set; } = string.Empty;

    public DateTimeOffset JoinedAt { get; set; }
}
