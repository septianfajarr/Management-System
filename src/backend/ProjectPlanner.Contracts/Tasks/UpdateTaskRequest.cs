namespace ProjectPlanner.Contracts.Tasks;

/// <summary>
/// Request pembaruan task (full update). <c>title</c> wajib; field lain
/// opsional. Mengubah <c>assignedTo</c> membutuhkan hak assign (Manager/Admin).
/// </summary>
public sealed record UpdateTaskRequest
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? AssignedTo { get; set; }

    public string? Priority { get; set; }

    public string? Status { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }
}
