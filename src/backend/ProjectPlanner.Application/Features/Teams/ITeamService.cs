using ProjectPlanner.Contracts.Teams;

namespace ProjectPlanner.Application.Features.Teams;

/// <summary>Use case tim + anggota tim. `team.manage` untuk mengubah.</summary>
public interface ITeamService
{
    Task<IReadOnlyList<TeamResponse>> ListAsync(CancellationToken cancellationToken);

    Task<TeamResponse> CreateAsync(CreateTeamRequest request, CancellationToken cancellationToken);

    Task<TeamResponse> GetAsync(Guid teamId, CancellationToken cancellationToken);

    Task<TeamResponse> UpdateAsync(Guid teamId, UpdateTeamRequest request, CancellationToken cancellationToken);

    Task ArchiveAsync(Guid teamId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TeamMemberResponse>> ListMembersAsync(Guid teamId, CancellationToken cancellationToken);

    Task<TeamMemberResponse> AddMemberAsync(Guid teamId, AddTeamMemberRequest request, CancellationToken cancellationToken);

    Task RemoveMemberAsync(Guid teamId, Guid userId, CancellationToken cancellationToken);
}

/// <summary>Error domain tim dengan kode stabil + HTTP status.</summary>
public sealed class TeamException : Exception
{
    public TeamException(string errorCode, string message, int statusCode = 404)
        : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }

    public string ErrorCode { get; }

    public int StatusCode { get; }
}
