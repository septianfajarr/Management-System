using Microsoft.AspNetCore.Diagnostics;
using ProjectPlanner.Application.Features.Tasks;

namespace ProjectPlanner.Api.Responses;

/// <summary>
/// Menerjemahkan <see cref="TaskException"/> domain menjadi ProblemDetails
/// dengan kode error stabil (mis. <c>task.not_found</c> 404,
/// <c>task.assignee.not_member</c> 400, <c>task.role.insufficient</c> 403,
/// <c>task.concurrency.conflict</c> 409). Exception lain dikembalikan
/// <c>false</c> agar penanganan default tetap berjalan.
/// </summary>
public sealed class TaskExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not TaskException taskException)
        {
            return false;
        }

        var problem = ApiProblemDetailsFactory.Create(
            code: taskException.ErrorCode,
            message: taskException.Message,
            statusCode: taskException.StatusCode,
            traceId: httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = taskException.StatusCode;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }
}
