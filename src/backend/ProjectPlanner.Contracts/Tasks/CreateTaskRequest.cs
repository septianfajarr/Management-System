namespace ProjectPlanner.Contracts.Tasks;

/// <summary>
/// Request pembuatan task. <c>title</c> wajib; <c>status</c> awal selalu
/// <c>ToDo</c>. <c>assignedTo</c> harus anggota proyek bila diisi.
/// </summary>
public sealed record CreateTaskRequest
{
    public Guid ProjectId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? AssignedTo { get; set; }

    public string Priority { get; set; } = "Medium";

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }
}
