using BCSStudyHub.Application.Ai;
using BCSStudyHub.Application.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BCSStudyHub.Api.Controllers;

/// <summary>AI topic suggestions for discovered content. Everything the AI produces is a Draft until a person reviews it.</summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Policy = PermissionCodes.SourcesManage)]
public sealed class AiClassificationController(ITopicClassificationService classification) : ControllerBase
{
    [HttpGet("discovered-content/{contentId:guid}/topic-suggestions")]
    public async Task<IActionResult> List(Guid contentId, CancellationToken cancellationToken) =>
        Ok(await classification.ListAsync(contentId, cancellationToken));

    [HttpPost("discovered-content/{contentId:guid}/topic-suggestions/generate")]
    public async Task<IActionResult> Generate(Guid contentId, CancellationToken cancellationToken) =>
        Ok(await classification.ClassifyAsync(contentId, AdminHttp.UserId(User), cancellationToken));

    [HttpPut("topic-suggestions/{suggestionId:guid}/review")]
    public async Task<IActionResult> Review(Guid suggestionId, [FromBody] TopicReviewRequest request, CancellationToken cancellationToken) =>
        Ok(await classification.ReviewAsync(suggestionId, request.Approve, AdminHttp.UserId(User), cancellationToken));

    [HttpGet("ai/usage/today")]
    public async Task<IActionResult> UsageToday(CancellationToken cancellationToken) =>
        Ok(await classification.GetUsageTodayAsync(cancellationToken));
}
