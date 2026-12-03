namespace ProjectPlanner.Contracts.ProjectMembers;

/// <summary>Request ubah role proyek. `Manager`/`Member`.</summary>
public sealed record UpdateProjectMemberRoleRequest
{
    public string ProjectRole { get; set; } = "Member";
}
