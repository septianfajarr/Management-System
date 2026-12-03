using Microsoft.AspNetCore.Diagnostics;
using ProjectPlanner.Application.Features.Notifications;

namespace ProjectPlanner.Api.Responses;

/// <summary>`NotificationException` → ProblemDetails.</summary>
public sealed class NotificationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not NotificationException notificationException)
        {
            return false;
        }

        var problem = ApiProblemDetailsFactory.Create(
            code: notificationException.ErrorCode,
            message: notificationException.Message,
            statusCode: notificationException.StatusCode,
            traceId: httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = notificationException.StatusCode;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }
}
