namespace ProjectPlanner.Api.Responses;

/// <summary>
/// Envelope respons standar API: <c>{ success, code, message, data }</c>.
/// </summary>
/// <typeparam name="T">Payload data; <c>null</c> untuk operasi tanpa body.</typeparam>
public sealed record ApiEnvelope<T>(
    bool Success,
    string Code,
    string Message,
    T? Data);

public static class ApiEnvelopeFactory
{
    public static ApiEnvelope<T> Success<T>(string code, string message, T data)
        => new ApiEnvelope<T>(true, code, message, data);

    public static ApiEnvelope<object?> Error(
        string code,
        string message,
        int statusCode,
        string? traceId,
        System.Collections.Generic.IReadOnlyDictionary<string, string[]>? errors = null)
        => new ApiEnvelope<object?>(false, code, message, null);
}
