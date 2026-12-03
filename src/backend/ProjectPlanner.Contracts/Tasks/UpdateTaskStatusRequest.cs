namespace ProjectPlanner.Contracts.Tasks;

/// <summary>
/// Request ubah status task.
/// </summary>
public sealed record UpdateTaskStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
