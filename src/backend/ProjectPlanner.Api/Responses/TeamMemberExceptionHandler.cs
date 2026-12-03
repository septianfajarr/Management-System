using Microsoft.AspNetCore.Diagnostics;
using ProjectPlanner.Application.Features.ProjectMembers;
using ProjectPlanner.Application.Features.Teams;

namespace ProjectPlanner.Api.Responses;

/// <summary>
/// Pemetaan `ProjectMemberException` + `TeamException` → ProblemDetails dengan
/// kode stabil + HTTP status. Exception lain `false`.
/// </summary>
public sealed class TeamMemberExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        string code;
        string message;
        int status;

        switch (exception)
        {
            case ProjectMemberException projectMember:
                code = projectMember.ErrorCode;
                message = projectMember.Message;
                status = projectMember.StatusCode;
                break;
            case TeamException team:
                code = team.ErrorCode;
                message = team.Message;
                status = team.StatusCode;
                break;
            default:
                return false;
        }

        var problem = ApiProblemDetailsFactory.Create(
            code: code,
            message: message,
            statusCode: status,
            traceId: httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken);

        return true;
    }
}
