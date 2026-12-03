using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectPlanner.Api.Authorization;

namespace ProjectPlanner.IntegrationTests.Support;

/// <summary>
/// Endpoint khusus pengujian policy otorisasi. Tidak pernah terdaftar di API
/// produksi karena assembly ini bukan bagian dari aplikasi; factory test
/// menambahkannya sebagai application part.
/// </summary>
[ApiController]
[Route("api/test/authorization")]
public sealed class TestAuthorizationController : ControllerBase
{
    [HttpGet("users")]
    [Authorize(Policy = AuthorizationPolicies.CanManageUsers)]
    public IActionResult ManageUsers() => Ok();

    [HttpGet("projects/{projectId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.CanViewProject)]
    public IActionResult ViewProject(Guid projectId) => Ok(new { projectId });

    [HttpGet("projects/{projectId:guid}/manage")]
    [Authorize(Policy = AuthorizationPolicies.CanManageProject)]
    public IActionResult ManageProject(Guid projectId) => Ok(new { projectId });

    [HttpGet("projects/{projectId:guid}/reports")]
    [Authorize(Policy = AuthorizationPolicies.CanViewReports)]
    public IActionResult ViewReports(Guid projectId) => Ok(new { projectId });
}
