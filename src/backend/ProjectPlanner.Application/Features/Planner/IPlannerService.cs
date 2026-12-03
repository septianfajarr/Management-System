using ProjectPlanner.Contracts.Planner;

namespace ProjectPlanner.Application.Features.Planner;

/// <summary>
/// Planner &amp; Calendar: kalender dari data aktual (task + proyek) dalam rentang
/// tanggal, hanya proyek yang boleh diakses. Tidak ada penyimpanan event baru.
/// </summary>
public interface IPlannerService
{
    Task<IReadOnlyList<PlannerEvent>> GetEventsAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        Guid? projectId,
        CancellationToken cancellationToken);
}
