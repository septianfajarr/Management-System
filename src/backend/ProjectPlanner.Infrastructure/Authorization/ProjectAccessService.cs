using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Authorization;

/// <summary>
/// Resolusi akses proyek: Administrator selalu memiliki akses penuh, user lain
/// hanya bila tercatat di <c>project_members</c>. Proyek yang tidak ada
/// diperlakukan tidak ditemukan; proyek arsip tetap dikenali untuk operasi
/// restore, sementara query proyek biasa menyaringnya keluar.
/// </summary>
public sealed class ProjectAccessService : IProjectAccessService
{
    private readonly IApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProjectAccessService(
        IApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<ProjectAccess> GetAccessAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        // Restore perlu menemukan proyek yang sudah diarsipkan; global query
        // filter (archived_at IS NULL) harus dinonaktifkan sementara.
        var projectExists = await _context.Projects
            .AsNoTracking()
            .IgnoreQueryFilters()
            .AnyAsync(project => project.Id == projectId, cancellationToken);

        if (!projectExists)
        {
            return ProjectAccess.None(projectId);
        }

        var user = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);

        if (user is null)
        {
            return ProjectAccess.None(projectId);
        }

        var isAdministrator = await _userManager.IsInRoleAsync(user, GlobalRoles.Administrator);

        var member = await _context.ProjectMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.ProjectId == projectId && candidate.UserId == userId,
                cancellationToken);

        return new ProjectAccess(projectId, member?.ProjectRole, isAdministrator);
    }
}
