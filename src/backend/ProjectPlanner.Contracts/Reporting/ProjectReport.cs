namespace ProjectPlanner.Contracts.Reporting;

/// <summary>Ringkasan laporan satu proyek.</summary>
public sealed record ProjectReport
{
    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string Priority { get; set; } = string.Empty;

    public Guid OwnerId { get; set; }

    public int TotalTasks { get; set; }

    public int CompletedTasks { get; set; }

    public int OpenTasks { get; set; }

    public int OverdueTasks { get; set; }

    public int ProgressPercent { get; set; }
}
