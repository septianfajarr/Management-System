using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Application.Features.Projects;
using ProjectPlanner.Contracts;
using ProjectPlanner.Contracts.Projects;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Domain.Enums;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Projects;

/// <summary>
/// Implementasi use case project: pembuatan, daftar, pembacaan, pembaruan, dan
/// arsip proyek. Otorisasi ada di policy API (<c>CanCreateProject</c>,
/// <c>CanViewProject</c>, <c>CanManageProject</c>); service tetap menolak resource
/// yang tidak ditemukan dengan <c>project.not_found</c>.
/// </summary>
public sealed class ProjectService : IProjectService
{
    private readonly IApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IProjectAccessService _projectAccessService;
    private readonly TimeProvider _timeProvider;

    public ProjectService(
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

    public async Task<ProjectResponse> CreateAsync(
        Guid ownerId,
        CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var project = new Project
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            StartDate = request.StartDate,
            DueDate = request.DueDate,
            Priority = ParsePriority(request.Priority),
            Status = ProjectStatus.Planning,
            OwnerId = ownerId,
            CreatedAt = now,
            UpdatedAt = now,
        };

        _context.Projects.Add(project);
        _context.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = ownerId,
            ProjectRole = ProjectRole.Manager,
            JoinedAt = now,
        });

        await _context.SaveChangesAsync(cancellationToken);

        var access = await _projectAccessService.GetAccessAsync(ownerId, project.Id, cancellationToken);
        var ownerName = await GetOwnerNameAsync(project.OwnerId, cancellationToken);

        return ToResponse(project, access, ownerName);
    }

    public async Task<PagedResponse<ProjectSummaryResponse>> ListAsync(
        Guid userId,
        int page,
        int pageSize,
        string? status,
        string? priority,
        Guid? ownerId,
        Guid? memberId,
        bool includeArchived,
        string? sort,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null)
        {
            return CreateEmptyPage(page, pageSize);
        }

        var isAdministrator = await _userManager.IsInRoleAsync(user, GlobalRoles.Administrator);
        var projects = await GetAccessibleProjectsAsync(userId, isAdministrator, includeArchived, cancellationToken);

        if (!string.IsNullOrWhiteSpace(status))
        {
            projects = projects
                .Where(project => string.Equals(project.Status.ToString(), status, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            projects = projects
                .Where(project => string.Equals(project.Priority.ToString(), priority, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (ownerId.HasValue)
        {
            projects = projects.Where(project => project.OwnerId == ownerId.Value).ToList();
        }

        if (memberId.HasValue)
        {
            var memberProjectIds = await _context.ProjectMembers
                .AsNoTracking()
                .Where(member => member.UserId == memberId.Value)
                .Select(member => member.ProjectId)
                .ToListAsync(cancellationToken);

            projects = projects.Where(project => memberProjectIds.Contains(project.Id)).ToList();
        }

        var ordered = ApplySort(projects, sort);
        var totalCount = ordered.Count;
        var totalPages = (int)Math.Ceiling(totalCount / (double)Math.Max(1, pageSize));
        var pageItems = ordered
            .Skip(Math.Max(0, page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var summaries = new List<ProjectSummaryResponse>();
        foreach (var project in pageItems)
        {
            var access = await ResolveAccessAsync(userId, project.Id, isAdministrator, cancellationToken);
            var ownerName = await GetOwnerNameAsync(project.OwnerId, cancellationToken);

            summaries.Add(ToSummary(project, access, ownerName));
        }

        return new PagedResponse<ProjectSummaryResponse>(
            Items: summaries,
            Page: page,
            PageSize: pageSize,
            TotalCount: totalCount,
            TotalPages: totalPages);
    }

    public async Task<ProjectResponse> GetAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var access = await _projectAccessService.GetAccessAsync(userId, projectId, cancellationToken);

        if (!access.CanView)
        {
            throw new ProjectException(ProjectErrorCodes.NotFound, "Project tidak ditemukan.");
        }

        var project = await GetProjectOrThrowAsync(projectId, cancellationToken);
        var ownerName = await GetOwnerNameAsync(project.OwnerId, cancellationToken);

        return ToResponse(project, access, ownerName);
    }

    public async Task<ProjectResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var access = await _projectAccessService.GetAccessAsync(userId, projectId, cancellationToken);
        var project = await GetProjectOrThrowAsync(projectId, cancellationToken);

        project.Name = request.Name.Trim();
        project.Description = request.Description;
        project.StartDate = request.StartDate;
        project.DueDate = request.DueDate;
        project.Priority = request.Priority is null ? project.Priority : ParsePriority(request.Priority);
        project.Status = request.Status is null ? project.Status : ParseStatus(request.Status);
        project.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync(cancellationToken);

        var ownerName = await GetOwnerNameAsync(project.OwnerId, cancellationToken);

        return ToResponse(project, access, ownerName);
    }

    public async Task ArchiveAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        var project = await GetProjectOrThrowAsync(projectId, cancellationToken);
        var archivedAt = _timeProvider.GetUtcNow().UtcDateTime;
        project.ArchivedAt = archivedAt;
        project.UpdatedAt = archivedAt;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task RestoreAsync(Guid userId, Guid projectId, CancellationToken cancellationToken)
    {
        return RestoreProjectAsync(projectId, cancellationToken);
    }

    private async Task<ProjectResponse> RestoreProjectAsync(Guid projectId, CancellationToken cancellationToken)
    {
        // Restore perlu menemukan proyek yang sudah diarsipkan; global query
        // filter (archived_at IS NULL) harus dinonaktifkan sementara.
        var project = await _context.Projects
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken);

        if (project is null)
        {
            throw new ProjectException(ProjectErrorCodes.NotFound, "Project tidak ditemukan.");
        }

        project.ArchivedAt = null;
        project.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync(cancellationToken);

        var access = new ProjectAccess(project.Id, ProjectRole.Manager, true);
        var ownerName = await GetOwnerNameAsync(project.OwnerId, cancellationToken);

        return ToResponse(project, access, ownerName);
    }

    private async Task<Project> GetProjectOrThrowAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var project = await _context.Projects
            .FirstOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken);

        if (project is null)
        {
            throw new ProjectException(ProjectErrorCodes.NotFound, "Project tidak ditemukan.");
        }

        return project;
    }

    private async Task<List<Project>> GetAccessibleProjectsAsync(
        Guid userId,
        bool isAdministrator,
        bool includeArchived,
        CancellationToken cancellationToken)
    {
        var query = _context.Projects.AsQueryable();

        if (!isAdministrator)
        {
            var memberProjectIds = await _context.ProjectMembers
                .AsNoTracking()
                .Where(member => member.UserId == userId)
                .Select(member => member.ProjectId)
                .ToListAsync(cancellationToken);

            if (memberProjectIds.Count == 0)
            {
                return new List<Project>();
            }

            query = query.Where(project => memberProjectIds.Contains(project.Id));
        }
        else if (includeArchived)
        {
            // Admin memakai includeArchived; global query filter dinonaktifkan
            // sementara sehingga proyek arsip ikut terbaca.
            query = query.IgnoreQueryFilters();
        }

        return await query.AsNoTracking().ToListAsync(cancellationToken);
    }

    private async Task<ProjectAccess> ResolveAccessAsync(
        Guid userId,
        Guid projectId,
        bool isAdministrator,
        CancellationToken cancellationToken)
    {
        var access = await _projectAccessService.GetAccessAsync(userId, projectId, cancellationToken);

        if (isAdministrator && !access.IsAdministrator)
        {
            return new ProjectAccess(projectId, null, true);
        }

        return access;
    }

    private async Task<string?> GetOwnerNameAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var owner = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == ownerId, cancellationToken);

        return owner?.FullName;
    }

    private static ProjectSummaryResponse ToSummary(Project project, ProjectAccess access, string? ownerName)
    {
        return new ProjectSummaryResponse
        {
            Id = project.Id,
            Name = project.Name,
            Status = project.Status.ToString(),
            Priority = project.Priority.ToString(),
            Description = project.Description,
            StartDate = project.StartDate,
            DueDate = project.DueDate,
            OwnerId = project.OwnerId,
            OwnerName = ownerName,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            MyProjectRole = access.IsAdministrator ? "Administrator" : access.Role?.ToString(),
            Capabilities = ProjectAccessRules.GetCapabilities(access),
        };
    }

    private static ProjectResponse ToResponse(Project project, ProjectAccess access, string? ownerName)
    {
        return new ProjectResponse
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            StartDate = project.StartDate,
            DueDate = project.DueDate,
            Status = project.Status.ToString(),
            Priority = project.Priority.ToString(),
            OwnerId = project.OwnerId,
            OwnerName = ownerName,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            ArchivedAt = project.ArchivedAt,
            MyProjectRole = access.IsAdministrator ? "Administrator" : access.Role?.ToString(),
            Capabilities = ProjectAccessRules.GetCapabilities(access),
        };
    }

    private static List<Project> ApplySort(List<Project> projects, string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return projects.OrderByDescending(project => project.CreatedAt).ToList();
        }

        return sort.ToLowerInvariant() switch
        {
            "name" => projects.OrderBy(project => project.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            "status" => projects.OrderBy(project => project.Status.ToString(), StringComparer.OrdinalIgnoreCase).ToList(),
            "priority" => projects.OrderBy(project => project.Priority.ToString(), StringComparer.OrdinalIgnoreCase).ToList(),
            "startdate" => projects.OrderBy(project => project.StartDate ?? DateOnly.MinValue).ToList(),
            "duedate" => projects.OrderBy(project => project.DueDate ?? DateOnly.MaxValue).ToList(),
            "createdat" => projects.OrderBy(project => project.CreatedAt).ToList(),
            _ => projects.OrderByDescending(project => project.CreatedAt).ToList(),
        };
    }

    private static PagedResponse<ProjectSummaryResponse> CreateEmptyPage(int page, int pageSize)
    {
        return new PagedResponse<ProjectSummaryResponse>(
            Items: new List<ProjectSummaryResponse>(),
            Page: page,
            PageSize: pageSize,
            TotalCount: 0,
            TotalPages: 0);
    }

    private static ProjectStatus ParseStatus(string? value)
    {
        return Enum.TryParse<ProjectStatus>(value, ignoreCase: true, out var status)
            ? status
            : ProjectStatus.Planning;
    }

    private static Priority ParsePriority(string? value)
    {
        return Enum.TryParse<Priority>(value, ignoreCase: true, out var priority)
            ? priority
            : Priority.Medium;
    }
}
