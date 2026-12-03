namespace ProjectPlanner.Contracts.Projects;

/// <summary>
/// Ringkasan proyek untuk daftar (dengan konteks akses user pada item).
/// </summary>
public sealed record ProjectSummaryResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string Priority { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public Guid OwnerId { get; set; }

    public string? OwnerName { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public string? MyProjectRole { get; set; }

    public IReadOnlyList<string> Capabilities { get; set; } = Array.Empty<string>();
}
