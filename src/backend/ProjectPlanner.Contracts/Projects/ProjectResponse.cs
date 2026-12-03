namespace ProjectPlanner.Contracts.Projects;

/// <summary>
/// Detail proyek untuk endpoint <c>GET /api/projects/{id}</c>, termasuk konteks
/// akses (<c>myProjectRole</c>) dan capability di dalam proyek.
/// </summary>
public sealed record ProjectResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Priority { get; set; } = string.Empty;

    public Guid OwnerId { get; set; }

    public string? OwnerName { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }

    public string? MyProjectRole { get; set; }

    public IReadOnlyList<string> Capabilities { get; set; } = Array.Empty<string>();
}
