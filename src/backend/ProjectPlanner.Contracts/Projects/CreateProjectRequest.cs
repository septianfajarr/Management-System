namespace ProjectPlanner.Contracts.Projects;

/// <summary>
/// Request pembuatan proyek. Nama wajib; prioritas opsional (default <c>Medium</c>).
/// Tanggal harus memenuhi rentang <c>dueDate &gt;= startDate</c> (dikontrol database).
/// </summary>
public sealed record CreateProjectRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public string Priority { get; set; } = "Medium";
}
