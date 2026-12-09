using BCSStudyHub.Application.Authorization;
using BCSStudyHub.Application.ContentSources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BCSStudyHub.Api.Controllers;

/// <summary>Read-only view of the daily monitoring runs (status, attempts, timestamps, counts).</summary>
[ApiController]
[Route("api/v1/admin/monitoring")]
[Authorize(Policy = PermissionCodes.SourcesManage)]
public sealed class MonitoringController(IMonitoringRunService runs) : ControllerBase
{
    [HttpGet("runs")]
    public async Task<IActionResult> ListRuns(
        [FromQuery] string? jobName,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        Ok(await runs.ListRunsAsync(jobName, pageNumber, pageSize, cancellationToken));
}
