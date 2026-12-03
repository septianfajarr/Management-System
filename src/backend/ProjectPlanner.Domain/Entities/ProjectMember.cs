using ProjectPlanner.Domain.Enums;

namespace ProjectPlanner.Domain.Entities;

public sealed class ProjectMember
{
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public ProjectRole ProjectRole { get; set; }
    public DateTimeOffset JoinedAt { get; set; }

    public Project Project { get; set; } = null!;
}
