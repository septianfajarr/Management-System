using ProjectPlanner.Contracts;
using ProjectPlanner.Contracts.Projects;

namespace ProjectPlanner.Client.Services;

/// <summary>
/// Pemanggil endpoint project (CRUD + arsip) dengan bearer token dari sesi.
/// </summary>
public sealed class ProjectService
{
    private readonly ApiClient _apiClient;
    private readonly AuthSession _session;

    public ProjectService(ApiClient apiClient, AuthSession session)
    {
        _apiClient = apiClient;
        _session = session;
    }

    public async Task<PagedResponse<ProjectSummaryResponse>> GetProjectsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
        => await _apiClient.GetProjectsAsync(
            _session.AccessToken ?? string.Empty,
            page,
            pageSize,
            cancellationToken);

    public async Task<ProjectResponse> CreateProjectAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
        => await _apiClient.CreateProjectAsync(
            _session.AccessToken ?? string.Empty,
            request,
            cancellationToken);

    public async Task<ProjectResponse> UpdateProjectAsync(
        Guid projectId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken = default)
        => await _apiClient.UpdateProjectAsync(
            _session.AccessToken ?? string.Empty,
            projectId,
            request,
            cancellationToken);

    public async Task ArchiveProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        => await _apiClient.ArchiveProjectAsync(
            _session.AccessToken ?? string.Empty,
            projectId,
            cancellationToken);

    public async Task RestoreProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        => await _apiClient.RestoreProjectAsync(
            _session.AccessToken ?? string.Empty,
            projectId,
            cancellationToken);
}
