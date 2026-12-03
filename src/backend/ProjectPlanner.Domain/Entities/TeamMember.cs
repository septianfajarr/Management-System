using ProjectPlanner.Domain.Enums;

namespace ProjectPlanner.Domain.Entities;

public sealed class TeamMember
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public TeamRole TeamRole { get; set; }
    public DateTimeOffset JoinedAt { get; set; }

    public Team Team { get; set; } = null!;
}
