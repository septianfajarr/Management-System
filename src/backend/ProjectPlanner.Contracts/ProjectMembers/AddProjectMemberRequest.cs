namespace ProjectPlanner.Contracts.ProjectMembers;

/// <summary>Request tambah anggota proyek. ProjectRole `Manager`/`Member`.</summary>
public sealed record AddProjectMemberRequest
{
    public Guid UserId { get; set; }

    public string ProjectRole { get; set; } = "Member";
}
