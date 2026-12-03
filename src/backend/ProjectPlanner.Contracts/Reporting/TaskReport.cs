namespace ProjectPlanner.Contracts.Reporting;

/// <summary>Ringkasan task per proyek untuk laporan task.</summary>
public sealed record TaskReport
{
    public Guid ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public int Total { get; set; }

    public int ToDo { get; set; }

    public int InProgress { get; set; }

    public int Review { get; set; }

    public int Completed { get; set; }

    public int Cancelled { get; set; }

    public int Overdue { get; set; }
}
