using ProjectPlanner.Contracts.ProjectMembers;

namespace ProjectPlanner.Application.Features.ProjectMembers;

/// <summary>Use case keanggotaan proyek. Otorisasi di service + `IProjectAccessService`.</summary>
public interface IProjectMemberService
{
    Task<IReadOnlyList<ProjectMemberResponse>> ListMembersAsync(Guid userId, Guid projectId, CancellationToken cancellationToken);

    Task<ProjectMemberResponse> AddMemberAsync(Guid userId, Guid projectId, AddProjectMemberRequest request, CancellationToken cancellationToken);

    Task<ProjectMemberResponse> UpdateMemberRoleAsync(Guid userId, Guid projectId, Guid targetUserId, UpdateProjectMemberRoleRequest request, CancellationToken cancellationToken);

    Task RemoveMemberAsync(Guid userId, Guid projectId, Guid targetUserId, CancellationToken cancellationToken);
}

/// <summary>Error domain keanggotaan proyek dengan kode stabil + HTTP status.</summary>
public sealed class ProjectMemberException : Exception
{
    public ProjectMemberException(string errorCode, string message, int statusCode = 404)
        : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }

    public string ErrorCode { get; }

    public int StatusCode { get; }
}
