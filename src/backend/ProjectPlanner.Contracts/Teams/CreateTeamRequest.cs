namespace ProjectPlanner.Contracts.Teams;

/// <summary>Request buat tim. Nama wajib.</summary>
public sealed record CreateTeamRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}
