namespace ProjectPlanner.Application.Features.Tasks;

/// <summary>
/// Error domain task dengan kode stabil + HTTP status untuk ProblemDetails.
/// </summary>
public sealed class TaskException : Exception
{
    public TaskException(string errorCode, string message, int statusCode = 404)
        : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }

    public string ErrorCode { get; }

    public int StatusCode { get; }
}
