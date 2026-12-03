using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Application.Features.Planner;
using ProjectPlanner.Contracts.Planner;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Planner;

/// <summary>
/// Kalender dari data aktual. Menggabungkan task dan proyek yang bertanggal,
/// non-archived, hanya proyek yang boleh diakses user, dalam rentang [from,to]
/// dengan pencocokan overlap. Tidak menulis database.
/// </summary>
public sealed class PlannerService : IPlannerService
{
    private readonly IApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PlannerService(IApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<PlannerEvent>> GetEventsAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        Guid? projectId,
        CancellationToken cancellationToken)
    {
        var accessibleProjectIds = await GetAccessibleProjectIdsAsync(userId, cancellationToken);

        if (accessibleProjectIds.Count == 0)
        {
            return Array.Empty<PlannerEvent>();
        }

        if (projectId.HasValue)
        {
            if (!accessibleProjectIds.Contains(projectId.Value))
            {
                return Array.Empty<PlannerEvent>();
            }

            accessibleProjectIds = new List<Guid> { projectId.Value };
        }

        var projectNames = await _context.Projects
            .AsNoTracking()
            .Where(project => accessibleProjectIds.Contains(project.Id))
            .ToDictionaryAsync(project => project.Id, project => project.Name, cancellationToken);

        var events = new List<PlannerEvent>();

        // Event proyek: startDate/dueDate aktual.
        var projects = await _context.Projects
            .AsNoTracking()
            .Where(project => accessibleProjectIds.Contains(project.Id))
            .Where(project => project.StartDate != null || project.DueDate != null)
            .ToListAsync(cancellationToken);

        foreach (var project in projects)
        {
            var start = project.StartDate ?? project.DueDate!.Value;
            var end = project.DueDate ?? project.StartDate!.Value;

            if (!Overlaps(start, end, from, to))
            {
                continue;
            }

            events.Add(new PlannerEvent
            {
                Id = project.Id,
                Type = "project",
                ProjectId = project.Id,
                ProjectName = project.Name,
                Title = project.Name,
                StartDate = start,
                EndDate = end,
                Status = project.Status.ToString(),
                Priority = project.Priority.ToString(),
            });
        }

        // Event task: startDate/dueDate aktual; task tanpa tanggal tidak masuk kalender.
        var tasks = await _context.Tasks
            .AsNoTracking()
            .Where(task => accessibleProjectIds.Contains(task.ProjectId))
            .Where(task => task.StartDate != null || task.DueDate != null)
            .ToListAsync(cancellationToken);

        foreach (var task in tasks)
        {
            var start = task.StartDate ?? task.DueDate!.Value;
            var end = task.DueDate ?? task.StartDate!.Value;

            if (!Overlaps(start, end, from, to))
            {
                continue;
            }

            events.Add(new PlannerEvent
            {
                Id = task.Id,
                Type = "task",
                ProjectId = task.ProjectId,
                ProjectName = projectNames.TryGetValue(task.ProjectId, out var name) ? name : null,
                Title = task.Title,
                StartDate = start,
                EndDate = end,
                Status = task.Status.ToString(),
                Priority = task.Priority.ToString(),
                AssignedTo = task.AssignedTo,
            });
        }

        return events
            .OrderBy(evt => evt.StartDate)
            .ThenBy(evt => evt.EndDate)
            .ThenBy(evt => evt.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<List<Guid>> GetAccessibleProjectIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        var isAdministrator = user is not null && await _userManager.IsInRoleAsync(user, GlobalRoles.Administrator);

        if (isAdministrator)
        {
            return await _context.Projects
                .AsNoTracking()
                .Select(project => project.Id)
                .ToListAsync(cancellationToken);
        }

        return await _context.ProjectMembers
            .AsNoTracking()
            .Where(member => member.UserId == userId)
            .Select(member => member.ProjectId)
            .ToListAsync(cancellationToken);
    }

    private static bool Overlaps(DateOnly eventStart, DateOnly eventEnd, DateOnly from, DateOnly to)
    {
        return eventStart <= to && eventEnd >= from;
    }
}
