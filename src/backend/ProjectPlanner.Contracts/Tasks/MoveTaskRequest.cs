namespace ProjectPlanner.Contracts.Tasks;

/// <summary>
/// Request Kanban: pindahkan task ke status + posisi <c>sortOrder</c> sekaligus.
/// </summary>
public sealed record MoveTaskRequest
{
    public string Status { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
