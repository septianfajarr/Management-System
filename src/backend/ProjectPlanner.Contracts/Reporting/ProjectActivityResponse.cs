namespace ProjectPlanner.Contracts.Reporting;

/// <summary>ProjectActivity (append-only) untuk `GET /api/projects/{id}/activities`.</summary>
public sealed record ProjectActivityResponse
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid UserId { get; set; }

    public string ActivityType { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public Guid? EntityId { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
