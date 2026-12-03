namespace ProjectPlanner.Contracts.Teams;

/// <summary>Request tambah anggota tim. TeamRole `Lead`/`Member`.</summary>
public sealed record AddTeamMemberRequest
{
    public Guid UserId { get; set; }

    public string TeamRole { get; set; } = "Member";
}
