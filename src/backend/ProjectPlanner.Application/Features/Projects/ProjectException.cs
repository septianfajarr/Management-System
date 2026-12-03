namespace ProjectPlanner.Application.Features.Projects;

/// <summary>
/// Error domain proyek yang membawa kode error stabil untuk dipetakan ke
/// ProblemDetails oleh API layer.
/// </summary>
public sealed class ProjectException : Exception
{
    public ProjectException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public string ErrorCode { get; }
}
