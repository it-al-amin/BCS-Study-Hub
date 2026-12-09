using BCSStudyHub.Application.Authorization;
using BCSStudyHub.Application.Practice;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BCSStudyHub.Api.Controllers;

/// <summary>
/// AI-drafted practice questions. Spending AI budget needs <c>sources.manage</c>; saving the drafts needs the matching
/// question permission. The drafts are normal Draft questions that a person must verify and publish.
/// </summary>
[ApiController]
[Route("api/v1/admin/practice-drafts")]
[Authorize(Policy = PermissionCodes.SourcesManage)]
public sealed class PracticeDraftsController(IPracticeDraftService drafts) : ControllerBase
{
    [HttpPost("materials/{materialId:guid}/mcq")]
    [Authorize(Policy = PermissionCodes.McqManage)]
    public async Task<IActionResult> Mcq(Guid materialId, [FromQuery] int count = 5, CancellationToken cancellationToken = default) =>
        Ok(await drafts.GenerateMcqDraftsAsync(materialId, count, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("materials/{materialId:guid}/written")]
    [Authorize(Policy = PermissionCodes.WrittenManage)]
    public async Task<IActionResult> Written(Guid materialId, CancellationToken cancellationToken = default) =>
        Ok(await drafts.GenerateWrittenDraftAsync(materialId, AdminHttp.UserId(User), cancellationToken));
}
