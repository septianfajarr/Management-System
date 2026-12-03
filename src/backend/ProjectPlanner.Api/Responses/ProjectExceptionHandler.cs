using Microsoft.AspNetCore.Diagnostics;
using ProjectPlanner.Application.Features.Projects;

namespace ProjectPlanner.Api.Responses;

/// <summary>
/// Menerjemahkan <see cref="ProjectException"/> domain menjadi ProblemDetails
/// 404 dengan kode error stabil (mis. <c>project.not_found</c>). Exception lain
/// dikembalikan <c>false</c> agar penanganan default tetap berjalan.
/// </summary>
public sealed class ProjectExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ProjectException projectException)
        {
            return false;
        }

        var problem = ApiProblemDetailsFactory.Create(
            code: projectException.ErrorCode,
            message: projectException.Message,
            statusCode: StatusCodes.Status404NotFound,
            traceId: httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }
}
