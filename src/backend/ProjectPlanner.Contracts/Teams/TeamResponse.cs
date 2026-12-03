namespace ProjectPlanner.Contracts.Teams;

/// <summary>Tim. TeamRole `Lead`/`Member` untuk anggota.</summary>
public sealed record TeamResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }

    public int MemberCount { get; set; }
}
