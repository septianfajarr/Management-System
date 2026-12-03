using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Application.Features.Reporting;
using ProjectPlanner.Contracts.Reporting;
using TaskStatus = ProjectPlanner.Domain.Enums.TaskStatus;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Reporting;

/// <summary>Laporan dari data aktual; hanya proyek akses; proyek arsip dikecualikan; task arsip dikecualikan.</summary>
public sealed class ReportingService : IReportingService, IProjectActivityService
{
    private readonly IApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IProjectAccessService _projectAccessService;

    public ReportingService(
        IApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IProjectAccessService projectAccessService)
    {
        _context = context;
        _userManager = userManager;
        _projectAccessService = projectAccessService;
    }

    public async Task<IReadOnlyList<ProjectReport>> GetProjectsReportAsync(Guid userId, CancellationToken cancellationToken)
    {
        var accessibleProjectIds = await GetAccessibleProjectIdsAsync(userId, cancellationToken);

        var projects = await _context.Projects
            .AsNoTracking()
            .Where(project => accessibleProjectIds.Contains(project.Id))
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);

        // task counts per project (non-archived)
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var allTasks = await _context.Tasks
            .AsNoTracking()
            .Where(task => accessibleProjectIds.Contains(task.ProjectId))
            .Select(task => new { task.ProjectId, task.Status, task.DueDate })
            .ToListAsync(cancellationToken);

        var totals = allTasks
            .GroupBy(task => task.ProjectId)
            .ToDictionary(
                group => group.Key,
                group => new
                {
                    Total = group.Count(),
                    Completed = group.Count(task => task.Status == TaskStatus.Completed),
                    Overdue = group.Count(task => task.Status != TaskStatus.Completed && task.Status != TaskStatus.Cancelled && task.DueDate is not null && task.DueDate < today),
                });

        var result = new List<ProjectReport>();
        foreach (var project in projects)
        {
            var counts = totals.TryGetValue(project.Id, out var value) ? value : null;
            var total = counts?.Total ?? 0;
            var completed = counts?.Completed ?? 0;
            var overdue = counts?.Overdue ?? 0;

            result.Add(new ProjectReport
            {
                ProjectId = project.Id,
                Name = project.Name,
                Status = project.Status.ToString(),
                Priority = project.Priority.ToString(),
                OwnerId = project.OwnerId,
                TotalTasks = total,
                CompletedTasks = completed,
                OpenTasks = total - completed,
                OverdueTasks = overdue,
                ProgressPercent = total == 0 ? 0 : (int)Math.Round(completed * 100.0 / total),
            });
        }

        return result;
    }

    public async Task<IReadOnlyList<TaskReport>> GetTasksReportAsync(Guid userId, CancellationToken cancellationToken)
    {
        var accessibleProjectIds = await GetAccessibleProjectIdsAsync(userId, cancellationToken);

        var projectNames = await _context.Projects
            .AsNoTracking()
            .Where(project => accessibleProjectIds.Contains(project.Id))
            .ToDictionaryAsync(project => project.Id, project => project.Name, cancellationToken);

        var tasks = await _context.Tasks
            .AsNoTracking()
            .Where(task => accessibleProjectIds.Contains(task.ProjectId))
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return tasks
            .GroupBy(task => task.ProjectId)
            .Select(group => new TaskReport
            {
                ProjectId = group.Key,
                ProjectName = projectNames.TryGetValue(group.Key, out var name) ? name : string.Empty,
                Total = group.Count(),
                ToDo = group.Count(task => task.Status == TaskStatus.ToDo),
                InProgress = group.Count(task => task.Status == TaskStatus.InProgress),
                Review = group.Count(task => task.Status == TaskStatus.Review),
                Completed = group.Count(task => task.Status == TaskStatus.Completed),
                Cancelled = group.Count(task => task.Status == TaskStatus.Cancelled),
                Overdue = group.Count(task => task.Status != TaskStatus.Completed && task.Status != TaskStatus.Cancelled && task.DueDate is not null && task.DueDate < today),
            })
            .OrderBy(report => report.ProjectName)
            .ToList();
    }

    public async Task<IReadOnlyList<ProjectActivityResponse>> ListAsync(Guid userId, Guid projectId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var access = await _projectAccessService.GetAccessAsync(userId, projectId, cancellationToken);
        if (!access.CanView)
        {
            return Array.Empty<ProjectActivityResponse>();
        }

        var activities = await _context.ProjectActivities
            .AsNoTracking()
            .Where(activity => activity.ProjectId == projectId)
            .OrderByDescending(activity => activity.CreatedAt)
            .Skip(Math.Max(0, page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return activities.Select(activity => new ProjectActivityResponse
        {
            Id = activity.Id,
            ProjectId = activity.ProjectId,
            UserId = activity.UserId,
            ActivityType = activity.ActivityType,
            EntityType = activity.EntityType,
            EntityId = activity.EntityId,
            Description = activity.Description,
            CreatedAt = activity.CreatedAt,
        }).ToList();
    }

    private async Task<List<Guid>> GetAccessibleProjectIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        var isAdministrator = user is not null && await _userManager.IsInRoleAsync(user, GlobalRoles.Administrator);

        if (isAdministrator)
        {
            return await _context.Projects.AsNoTracking().Select(project => project.Id).ToListAsync(cancellationToken);
        }

        return await _context.ProjectMembers
            .AsNoTracking()
            .Where(member => member.UserId == userId)
            .Select(member => member.ProjectId)
            .ToListAsync(cancellationToken);
    }
}
