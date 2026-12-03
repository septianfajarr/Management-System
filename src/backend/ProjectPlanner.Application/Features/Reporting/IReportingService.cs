using ProjectPlanner.Contracts.Reporting;

namespace ProjectPlanner.Application.Features.Reporting;

/// <summary>Laporan proyek + task untuk proyek yang boleh diakses. Tidak menulis data.</summary>
public interface IReportingService
{
    Task<IReadOnlyList<ProjectReport>> GetProjectsReportAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TaskReport>> GetTasksReportAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>ProjectActivity append-only read. Otorisasi `CanViewProject`.</summary>
public interface IProjectActivityService
{
    Task<IReadOnlyList<ProjectActivityResponse>> ListAsync(Guid userId, Guid projectId, int page, int pageSize, CancellationToken cancellationToken);
}
