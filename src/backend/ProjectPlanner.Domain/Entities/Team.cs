using ProjectPlanner.Domain.Common;

namespace ProjectPlanner.Domain.Entities;

public sealed class Team : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }

    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
}
