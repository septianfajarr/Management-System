using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Application.Features.ProjectMembers;
using ProjectPlanner.Contracts.ProjectMembers;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Domain.Enums;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.ProjectMembers;

/// <summary>
/// Keanggotaan proyek. Otorisasi lewat `IProjectAccessService`
/// (`CanViewProject`/`CanManageProjectMembers`); invarian: proyek selalu punya
/// minimal satu Manager; Owner selalu Manager dan tidak dikeluarkan; assigned
/// task membership FK dijaga (assignee task diclear saat member keluar).
/// </summary>
public sealed class ProjectMemberService : IProjectMemberService
{
    private readonly IApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IProjectAccessService _projectAccessService;
    private readonly TimeProvider _timeProvider;

    public ProjectMemberService(
        IApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IProjectAccessService projectAccessService,
        TimeProvider timeProvider)
    {
        _context = context;
        _userManager = userManager;
        _projectAccessService = projectAccessService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<ProjectMemberResponse>> ListMembersAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        await EnsureCanViewAsync(userId, projectId, cancellationToken);

        var ownerId = await _context.Projects
            .AsNoTracking()
            .Where(project => project.Id == projectId)
            .Select(project => project.OwnerId)
            .FirstOrDefaultAsync(cancellationToken);

        var members = await _context.ProjectMembers
            .AsNoTracking()
            .Where(member => member.ProjectId == projectId)
            .OrderBy(member => member.ProjectRole)
            .ThenBy(member => member.JoinedAt)
            .ToListAsync(cancellationToken);

        var responses = new List<ProjectMemberResponse>();
        foreach (var member in members)
        {
            responses.Add(await ToResponseAsync(member, ownerId, cancellationToken));
        }

        return responses;
    }

    public async Task<ProjectMemberResponse> AddMemberAsync(Guid userId, Guid projectId, AddProjectMemberRequest request, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(userId, projectId, cancellationToken);

        var project = await GetProjectOrThrowAsync(projectId, cancellationToken);
        await EnsureUserExistsAsync(request.UserId, cancellationToken);

        var role = ParseProjectRole(request.ProjectRole);

        var existing = await _context.ProjectMembers
            .FirstOrDefaultAsync(member => member.ProjectId == projectId && member.UserId == request.UserId, cancellationToken);

        if (existing is not null)
        {
            throw new ProjectMemberException("project_member.already_member", "User sudah menjadi anggota proyek.", 409);
        }

        var now = _timeProvider.GetUtcNow();
        var member = new ProjectMember
        {
            ProjectId = projectId,
            UserId = request.UserId,
            ProjectRole = role,
            JoinedAt = now,
        };

        _context.ProjectMembers.Add(member);
        await _context.SaveChangesAsync(cancellationToken);

        return await ToResponseAsync(member, project.OwnerId, cancellationToken);
    }

    public async Task<ProjectMemberResponse> UpdateMemberRoleAsync(Guid userId, Guid projectId, Guid targetUserId, UpdateProjectMemberRoleRequest request, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(userId, projectId, cancellationToken);

        var project = await GetProjectOrThrowAsync(projectId, cancellationToken);

        var member = await _context.ProjectMembers
            .FirstOrDefaultAsync(candidate => candidate.ProjectId == projectId && candidate.UserId == targetUserId, cancellationToken);

        if (member is null)
        {
            throw new ProjectMemberException("project_member.not_member", "User bukan anggota proyek.", 404);
        }

        var newRole = ParseProjectRole(request.ProjectRole);
        var isOwner = targetUserId == project.OwnerId;

        // Owner proyek selalu Manager.
        if (isOwner && newRole != ProjectRole.Manager)
        {
            throw new ProjectMemberException("project_member.owner_manager", "Owner proyek harus tetap Manager.", 409);
        }

        // Proyek selalu punya minimal satu Manager.
        if (member.ProjectRole == ProjectRole.Manager && newRole != ProjectRole.Manager)
        {
            var managerCount = await _context.ProjectMembers
                .CountAsync(candidate => candidate.ProjectId == projectId && candidate.ProjectRole == ProjectRole.Manager, cancellationToken);

            if (managerCount <= 1)
            {
                throw new ProjectMemberException("project_member.last_manager", "Proyek harus punya minimal satu Manager.", 409);
            }
        }

        member.ProjectRole = newRole;
        await _context.SaveChangesAsync(cancellationToken);

        return await ToResponseAsync(member, project.OwnerId, cancellationToken);
    }

    public async Task RemoveMemberAsync(Guid userId, Guid projectId, Guid targetUserId, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(userId, projectId, cancellationToken);

        var project = await GetProjectOrThrowAsync(projectId, cancellationToken);

        var member = await _context.ProjectMembers
            .FirstOrDefaultAsync(candidate => candidate.ProjectId == projectId && candidate.UserId == targetUserId, cancellationToken);

        if (member is null)
        {
            throw new ProjectMemberException("project_member.not_member", "User bukan anggota proyek.", 404);
        }

        // Owner proyek tidak bisa dikeluarkan.
        if (targetUserId == project.OwnerId)
        {
            throw new ProjectMemberException("project_member.owner_cannot_remove", "Owner proyek tidak dapat dikeluarkan.", 409);
        }

        // Proyek selalu punya minimal satu Manager.
        if (member.ProjectRole == ProjectRole.Manager)
        {
            var managerCount = await _context.ProjectMembers
                .CountAsync(candidate => candidate.ProjectId == projectId && candidate.ProjectRole == ProjectRole.Manager, cancellationToken);

            if (managerCount <= 1)
            {
                throw new ProjectMemberException("project_member.last_manager", "Proyek harus punya minimal satu Manager.", 409);
            }
        }

        // FK komposit (project_id, assigned_to) -> project_members; bersihkan assignment task.
        var now = _timeProvider.GetUtcNow();
        var assignedTasks = await _context.Tasks
            .Where(task => task.ProjectId == projectId && task.AssignedTo == targetUserId)
            .ToListAsync(cancellationToken);

        foreach (var task in assignedTasks)
        {
            task.AssignedTo = null;
            task.UpdatedAt = now;
        }

        _context.ProjectMembers.Remove(member);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureCanViewAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var access = await _projectAccessService.GetAccessAsync(userId, projectId, cancellationToken);
        if (!access.CanView)
        {
            throw new ProjectMemberException("project.not_found", "Project tidak ditemukan.", 404);
        }
    }

    private async Task EnsureCanManageAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var access = await _projectAccessService.GetAccessAsync(userId, projectId, cancellationToken);
        if (!access.CanView)
        {
            throw new ProjectMemberException("project.not_found", "Project tidak ditemukan.", 404);
        }

        if (!access.CanManage)
        {
            throw new ProjectMemberException("project.role.insufficient", "Hanya Manager proyek atau Administrator.", 403);
        }
    }

    private async Task<Project> GetProjectOrThrowAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _context.Projects.FirstOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken);
        if (project is null)
        {
            throw new ProjectMemberException("project.not_found", "Project tidak ditemukan.", 404);
        }

        return project;
    }

    private async Task EnsureUserExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var exists = await _userManager.Users.AsNoTracking().AnyAsync(user => user.Id == userId, cancellationToken);
        if (!exists)
        {
            throw new ProjectMemberException("user.not_found", "User tidak ditemukan.", 404);
        }
    }

    private async Task<ProjectMemberResponse> ToResponseAsync(ProjectMember member, Guid ownerId, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == member.UserId, cancellationToken);

        return new ProjectMemberResponse
        {
            ProjectId = member.ProjectId,
            UserId = member.UserId,
            UserName = user?.UserName,
            FullName = user?.FullName,
            Email = user?.Email,
            ProjectRole = member.ProjectRole.ToString(),
            JoinedAt = member.JoinedAt,
            IsOwner = member.UserId == ownerId,
        };
    }

    private static ProjectRole ParseProjectRole(string? value)
    {
        return string.Equals(value, "Manager", StringComparison.OrdinalIgnoreCase)
            ? ProjectRole.Manager
            : ProjectRole.Member;
    }
}
