using BCSStudyHub.Application.Admin;
using BCSStudyHub.Application.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BCSStudyHub.Api.Controllers;

/// <summary>Admin dashboard for the automated content pipeline: source health, review queues, AI budget and the daily job.</summary>
[ApiController]
[Route("api/v1/admin/pipeline")]
[Authorize(Policy = PermissionCodes.AdminAccess)]
public sealed class PipelineOverviewController(IPipelineOverviewService overview) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) => Ok(await overview.GetAsync(cancellationToken));
}
