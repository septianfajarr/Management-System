namespace ProjectPlanner.Contracts.Planner;

/// <summary>
/// Event kalender dari task atau proyek. Sumber data aktual; tidak menyimpan
/// entity terpisah. Tanggal tanpa waktu.
/// </summary>
public sealed record PlannerEvent
{
    public Guid Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public Guid ProjectId { get; set; }

    public string? ProjectName { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Priority { get; set; }

    public Guid? AssignedTo { get; set; }
}
