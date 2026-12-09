using BCSStudyHub.Application.Authorization;
using BCSStudyHub.Application.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BCSStudyHub.Api.Controllers;

/// <summary>AI-assisted chapter outlines for shared books. Everything is a draft until a library manager approves chapters and applies them.</summary>
[ApiController]
[Route("api/v1/admin/library")]
[Authorize(Policy = PermissionCodes.LibraryManage)]
public sealed class BookAnalysisController(IBookAnalysisService analyses) : ControllerBase
{
    [HttpGet("resources/{resourceId:guid}/analyses")]
    public async Task<IActionResult> List(Guid resourceId, CancellationToken cancellationToken) => Ok(await analyses.ListAsync(resourceId, cancellationToken));

    [HttpPost("resources/{resourceId:guid}/analyses")]
    public async Task<IActionResult> Analyze(Guid resourceId, [FromBody] AnalyzeBookRequest request, CancellationToken cancellationToken)
    {
        var created = await analyses.AnalyzeAsync(resourceId, request, AdminHttp.UserId(User), cancellationToken);
        return CreatedAtAction(nameof(Get), new { analysisId = created.Id }, created);
    }

    [HttpGet("analyses/{analysisId:guid}")]
    public async Task<IActionResult> Get(Guid analysisId, CancellationToken cancellationToken) => Ok(await analyses.GetAsync(analysisId, cancellationToken));

    [HttpPut("analyses/{analysisId:guid}/chapters/{chapterId:guid}/review")]
    public async Task<IActionResult> ReviewChapter(Guid analysisId, Guid chapterId, [FromBody] BookChapterReviewRequest request, CancellationToken cancellationToken) =>
        Ok(await analyses.ReviewChapterAsync(analysisId, chapterId, request.Approve, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("analyses/{analysisId:guid}/apply")]
    public async Task<IActionResult> Apply(Guid analysisId, CancellationToken cancellationToken) =>
        Ok(await analyses.ApplyAsync(analysisId, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("analyses/{analysisId:guid}/discard")]
    public async Task<IActionResult> Discard(Guid analysisId, CancellationToken cancellationToken) =>
        Ok(await analyses.DiscardAsync(analysisId, AdminHttp.UserId(User), cancellationToken));
}
