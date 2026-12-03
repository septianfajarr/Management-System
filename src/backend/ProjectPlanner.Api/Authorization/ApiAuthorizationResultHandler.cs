using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using ProjectPlanner.Api.Responses;

namespace ProjectPlanner.Api.Authorization;

/// <summary>
/// Menulis respons JSON ProblemDetails untuk permintaan terlarang: 404 bila
/// proyek tidak boleh diketahui, 403 bila hak kurang. Request tanpa token tetap
/// ditangani challenge default (401).
/// </summary>
public sealed class ApiAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private const string ForbiddenCode = "auth.forbidden";

    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (!authorizeResult.Forbidden)
        {
            await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var failure = authorizeResult.AuthorizationFailure;
        var projectNotFound = failure is not null
            && failure.FailureReasons.Any(reason => string.Equals(
                reason.Message,
                AuthorizationFailureCodes.ProjectNotFound,
                StringComparison.Ordinal));

        var statusCode = projectNotFound
            ? StatusCodes.Status404NotFound
            : StatusCodes.Status403Forbidden;

        var code = projectNotFound
            ? AuthorizationFailureCodes.ProjectNotFound
            : ForbiddenCode;

        var message = projectNotFound
            ? "Proyek tidak ditemukan."
            : "Anda tidak memiliki akses untuk aksi ini.";

        var problem = ApiProblemDetailsFactory.Create(
            code,
            message,
            statusCode,
            context.TraceIdentifier);

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}
