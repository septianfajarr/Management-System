using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Authorization;
using ProjectPlanner.Api.Responses;
using ProjectPlanner.Application.Features.ProjectMembers;
using ProjectPlanner.Contracts.ProjectMembers;

namespace ProjectPlanner.Api.Controllers;

/// <summary>
/// Keanggotaan proyek. `GET` `CanViewProject`; mutasi `CanManageProjectMembers`.
/// Invarian owner/last-manager di service.
/// </summary>
[ApiController]
[Route("api/projects/{projectId:guid}/members")]
[Authorize]
public sealed class ProjectMembersController : ControllerBase
{
    private readonly IProjectMemberService _projectMemberService;

    public ProjectMembersController(IProjectMemberService projectMemberService)
    {
        _projectMemberService = projectMemberService;
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.CanViewProject)]
    public async Task<IActionResult> List(Guid projectId, CancellationToken cancellationToken)
    {
        var members = await _projectMemberService.ListMembersAsync(GetUserId(), projectId, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("project_member.list", "Anggota proyek berhasil diambil", members));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.CanManageProjectMembers)]
    public async Task<IActionResult> Add(
        Guid projectId,
        [FromBody] AddProjectMemberRequest request,
        CancellationToken cancellationToken)
    {
        var member = await _projectMemberService.AddMemberAsync(GetUserId(), projectId, request, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("project_member.added", "Anggota proyek ditambahkan", member));
    }

    [HttpPut("{userId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageProjectMembers)]
    public async Task<IActionResult> UpdateRole(
        Guid projectId,
        Guid userId,
        [FromBody] UpdateProjectMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var member = await _projectMemberService.UpdateMemberRoleAsync(GetUserId(), projectId, userId, request, cancellationToken);

        return Ok(ApiEnvelopeFactory.Success("project_member.role.updated", "Role anggota diperbarui", member));
    }

    [HttpDelete("{userId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanManageProjectMembers)]
    public async Task<IActionResult> Remove(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        await _projectMemberService.RemoveMemberAsync(GetUserId(), projectId, userId, cancellationToken);

        return NoContent();
    }

    private Guid GetUserId()
    {
        var value = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        return Guid.Parse(value ?? Guid.Empty.ToString());
    }
}
