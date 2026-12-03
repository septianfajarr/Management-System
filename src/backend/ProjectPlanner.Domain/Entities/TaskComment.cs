using ProjectPlanner.Domain.Common;

namespace ProjectPlanner.Domain.Entities;

public sealed class TaskComment : BaseEntity
{
    public Guid TaskId { get; set; }
    public Guid UserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }

    public ProjectTask Task { get; set; } = null!;
}
