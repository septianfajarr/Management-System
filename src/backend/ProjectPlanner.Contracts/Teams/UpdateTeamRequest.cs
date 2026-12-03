namespace ProjectPlanner.Contracts.Teams;

/// <summary>Request ubah tim. Nama wajib.</summary>
public sealed record UpdateTeamRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}
