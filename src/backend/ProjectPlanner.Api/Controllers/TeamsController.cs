using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Authorization;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.Teams;
using ProjectPlanner.Contracts.Teams;

namespace ProjectPlanner.Api.Controllers;

/// <summary>
/// Team Management. `GET` login; mutasi `CanManageTeams` (`team.manage`).
/// </summary>
[ApiController]
[Route("api/teams")]
[Authorize]
public sealed class TeamsController : ControllerBase
{
    private readonly ITeamService _teamService;

    public TeamsController(ITeamService teamService)
    {
        _teamService = teamService;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var teams = await _teamService.ListAsync(cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("team.list", "Tim berhasil diambil", teams));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.CanManageTeams)]
    public async Task<IActionResult> Create([FromBody] CreateTeamRequest request, CancellationToken cancellationToken)
    {
        var team = await _teamService.CreateAsync(request, cancellationToken);

        return Created(
            $"/api/teams/{team.Id}",
            ApiEnvelopeFactory.Success("team.created", "Tim berhasil dibuat", team));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var team = await _teamService.GetAsync(id, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("team.fetched", "Tim berhasil diambil", team));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageTeams)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTeamRequest request, CancellationToken cancellationToken)
    {
        var team = await _teamService.UpdateAsync(id, request, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("team.updated", "Tim berhasil diperbarui", team));
    }

    [HttpPost("{id:guid}/archive")]
    [Authorize(Policy = AuthorizationPolicies.CanManageTeams)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await _teamService.ArchiveAsync(id, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}/members")]
    public async Task<IActionResult> ListMembers(Guid id, CancellationToken cancellationToken)
    {
        var members = await _teamService.ListMembersAsync(id, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("team_member.list", "Anggota tim berhasil diambil", members));
    }

    [HttpPost("{id:guid}/members")]
    [Authorize(Policy = AuthorizationPolicies.CanManageTeams)]
    public async Task<IActionResult> AddMember(Guid id, [FromBody] AddTeamMemberRequest request, CancellationToken cancellationToken)
    {
        var member = await _teamService.AddMemberAsync(id, request, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("team_member.added", "Anggota tim ditambahkan", member));
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageTeams)]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await _teamService.RemoveMemberAsync(id, userId, cancellationToken);

        return NoContent();
    }
}
