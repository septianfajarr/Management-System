using ProjectPlanner.Domain.Common;
using ProjectPlanner.Domain.Enums;
using TaskStatus = ProjectPlanner.Domain.Enums.TaskStatus;

namespace ProjectPlanner.Domain.Entities;

/// <summary>
/// Nama entity sengaja bukan <c>Task</c> untuk menghindari tabrakan dengan
/// <see cref="System.Threading.Tasks.Task"/>. Tabel tetap bernama <c>tasks</c>.
/// </summary>
public sealed class ProjectTask : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid? AssignedTo { get; set; }
    public Guid CreatedBy { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskStatus Status { get; set; }
    public Priority Priority { get; set; }
    public int SortOrder { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }

    public Project Project { get; set; } = null!;
    public ICollection<TaskComment> Comments { get; set; } = new List<TaskComment>();
}
