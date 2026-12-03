using Microsoft.AspNetCore.Mvc;

namespace ProjectPlanner.Api.Responses;

/// <summary>
/// Membuat ProblemDetails konsisten untuk error API (RFC 9457 + envelope code).
/// </summary>
public static class ApiProblemDetailsFactory
{
    public static ProblemDetails Create(
        string code,
        string message,
        int statusCode,
        string? traceId,
        System.Collections.Generic.IReadOnlyDictionary<string, string[]>? errors = null)
    {
        var problemDetails = new ProblemDetails
        {
            Type = $"https://projectplanner.local/errors/{code}",
            Title = message,
            Status = statusCode,
            Detail = message,
            Instance = "/api",
        };

        problemDetails.Extensions["code"] = code;

        if (errors is not null)
        {
            problemDetails.Extensions["errors"] = errors;
        }

        return problemDetails;
    }
}
