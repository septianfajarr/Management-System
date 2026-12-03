namespace ProjectPlanner.Contracts.ProjectMembers;

/// <summary>Keanggotaan proyek. ProjectRole `Manager`/`Member`.</summary>
public sealed record ProjectMemberResponse
{
    public Guid ProjectId { get; set; }

    public Guid UserId { get; set; }

    public string? UserName { get; set; }

    public string? FullName { get; set; }

    public string? Email { get; set; }

    public string ProjectRole { get; set; } = string.Empty;

    public DateTimeOffset JoinedAt { get; set; }

    public bool IsOwner { get; set; }
}
