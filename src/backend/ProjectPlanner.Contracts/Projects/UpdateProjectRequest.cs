namespace ProjectPlanner.Contracts.Projects;

/// <summary>
/// Request pembaruan proyek (full update). Nama wajib; field lain opsional.
/// </summary>
public sealed record UpdateProjectRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public string? Priority { get; set; }

    public string? Status { get; set; }
}
