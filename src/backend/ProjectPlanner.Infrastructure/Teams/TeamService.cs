using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Application.Features.Teams;
using ProjectPlanner.Contracts.Teams;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Domain.Enums;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Teams;

/// <summary>
/// Tim + anggota tim. `team.manage` di API; nama unik (`ux_teams_name`);
/// non-archived; `TeamRole` `Lead`/`Member`.
/// </summary>
public sealed class TeamService : ITeamService
{
    private readonly IApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TimeProvider _timeProvider;

    public TeamService(IApplicationDbContext context, UserManager<ApplicationUser> userManager, TimeProvider timeProvider)
    {
        _context = context;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<TeamResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var teams = await _context.Teams.AsNoTracking().OrderBy(team => team.Name).ToListAsync(cancellationToken);

        var result = new List<TeamResponse>();
        foreach (var team in teams)
        {
            result.Add(await ToResponseAsync(team, cancellationToken));
        }

        return result;
    }

    public async Task<TeamResponse> CreateAsync(CreateTeamRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        await EnsureUniqueNameAsync(name, null, cancellationToken);

        var now = _timeProvider.GetUtcNow();
        var team = new Team { Name = name, Description = request.Description, CreatedAt = now, UpdatedAt = now };

        _context.Teams.Add(team);
        await SaveTeamAsync(cancellationToken);

        return await ToResponseAsync(team, cancellationToken);
    }

    public async Task<TeamResponse> GetAsync(Guid teamId, CancellationToken cancellationToken)
    {
        var team = await GetTeamOrThrowAsync(teamId, cancellationToken);
        return await ToResponseAsync(team, cancellationToken);
    }

    public async Task<TeamResponse> UpdateAsync(Guid teamId, UpdateTeamRequest request, CancellationToken cancellationToken)
    {
        var team = await GetTeamOrThrowAsync(teamId, cancellationToken);

        var name = request.Name.Trim();
        await EnsureUniqueNameAsync(name, teamId, cancellationToken);

        team.Name = name;
        team.Description = request.Description;
        team.UpdatedAt = _timeProvider.GetUtcNow();

        await SaveTeamAsync(cancellationToken);

        return await ToResponseAsync(team, cancellationToken);
    }

    public async Task ArchiveAsync(Guid teamId, CancellationToken cancellationToken)
    {
        var team = await GetTeamOrThrowAsync(teamId, cancellationToken);
        var now = _timeProvider.GetUtcNow();
        team.ArchivedAt = now;
        team.UpdatedAt = now;

        await SaveTeamAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TeamMemberResponse>> ListMembersAsync(Guid teamId, CancellationToken cancellationToken)
    {
        await GetTeamOrThrowAsync(teamId, cancellationToken);

        var members = await _context.TeamMembers
            .AsNoTracking()
            .Where(member => member.TeamId == teamId)
            .OrderBy(member => member.TeamRole)
            .ThenBy(member => member.JoinedAt)
            .ToListAsync(cancellationToken);

        var result = new List<TeamMemberResponse>();
        foreach (var member in members)
        {
            result.Add(await ToMemberResponseAsync(member, cancellationToken));
        }

        return result;
    }

    public async Task<TeamMemberResponse> AddMemberAsync(Guid teamId, AddTeamMemberRequest request, CancellationToken cancellationToken)
    {
        await GetTeamOrThrowAsync(teamId, cancellationToken);

        var userExists = await _userManager.Users.AsNoTracking().AnyAsync(user => user.Id == request.UserId, cancellationToken);
        if (!userExists)
        {
            throw new TeamException("user.not_found", "User tidak ditemukan.", 404);
        }

        var existing = await _context.TeamMembers
            .FirstOrDefaultAsync(member => member.TeamId == teamId && member.UserId == request.UserId, cancellationToken);

        if (existing is not null)
        {
            throw new TeamException("team_member.already_member", "User sudah menjadi anggota tim.", 409);
        }

        var member = new TeamMember
        {
            TeamId = teamId,
            UserId = request.UserId,
            TeamRole = ParseTeamRole(request.TeamRole),
            JoinedAt = _timeProvider.GetUtcNow(),
        };

        _context.TeamMembers.Add(member);
        await _context.SaveChangesAsync(cancellationToken);

        return await ToMemberResponseAsync(member, cancellationToken);
    }

    public async Task RemoveMemberAsync(Guid teamId, Guid userId, CancellationToken cancellationToken)
    {
        await GetTeamOrThrowAsync(teamId, cancellationToken);

        var member = await _context.TeamMembers
            .FirstOrDefaultAsync(candidate => candidate.TeamId == teamId && candidate.UserId == userId, cancellationToken);

        if (member is null)
        {
            throw new TeamException("team_member.not_member", "User bukan anggota tim.", 404);
        }

        _context.TeamMembers.Remove(member);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveTeamAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new TeamException("team.name.conflict", "Nama tim sudah digunakan.", 409);
        }
    }

    private async Task EnsureUniqueNameAsync(string name, Guid? excludeTeamId, CancellationToken cancellationToken)
    {
        var query = _context.Teams
            .IgnoreQueryFilters()
            .Where(team => team.ArchivedAt == null);

        if (excludeTeamId.HasValue)
        {
            query = query.Where(team => team.Id != excludeTeamId.Value);
        }

        var conflict = await query.AnyAsync(team => team.Name.ToLower() == name.ToLower(), cancellationToken);
        if (conflict)
        {
            throw new TeamException("team.name.conflict", "Nama tim sudah digunakan.", 409);
        }
    }

    private async Task<Team> GetTeamOrThrowAsync(Guid teamId, CancellationToken cancellationToken)
    {
        var team = await _context.Teams.FirstOrDefaultAsync(candidate => candidate.Id == teamId, cancellationToken);
        if (team is null)
        {
            throw new TeamException("team.not_found", "Tim tidak ditemukan.", 404);
        }

        return team;
    }

    private async Task<TeamResponse> ToResponseAsync(Team team, CancellationToken cancellationToken)
    {
        var memberCount = await _context.TeamMembers.CountAsync(member => member.TeamId == team.Id, cancellationToken);

        return new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            Description = team.Description,
            CreatedAt = team.CreatedAt,
            UpdatedAt = team.UpdatedAt,
            ArchivedAt = team.ArchivedAt,
            MemberCount = memberCount,
        };
    }

    private async Task<TeamMemberResponse> ToMemberResponseAsync(TeamMember member, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == member.UserId, cancellationToken);

        return new TeamMemberResponse
        {
            TeamId = member.TeamId,
            UserId = member.UserId,
            UserName = user?.UserName,
            FullName = user?.FullName,
            Email = user?.Email,
            TeamRole = member.TeamRole.ToString(),
            JoinedAt = member.JoinedAt,
        };
    }

    private static TeamRole ParseTeamRole(string? value)
    {
        return string.Equals(value, "Lead", StringComparison.OrdinalIgnoreCase)
            ? TeamRole.Lead
            : TeamRole.Member;
    }
}
