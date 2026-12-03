namespace ProjectPlanner.Application.Authentication;

/// <summary>
/// Error domain autentikasi yang membawa kode error stabil untuk dipetakan
/// ke ProblemDetails oleh API layer.
/// </summary>
public sealed class AuthenticationException : Exception
{
    public AuthenticationException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public string ErrorCode { get; }
}
