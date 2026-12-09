using BCSStudyHub.Application.Authorization;
using BCSStudyHub.Application.StudyMaterials;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BCSStudyHub.Api.Controllers;

/// <summary>Learner view of study notes: published materials only.</summary>
[ApiController]
[Route("api/v1/study-materials")]
[Authorize]
public sealed class StudyMaterialsController(IStudyMaterialService materials) : ControllerBase
{
    [HttpGet("topics/{syllabusItemId:guid}")]
    public async Task<IActionResult> ForTopic(Guid syllabusItemId, CancellationToken cancellationToken) =>
        Ok(await materials.ListPublishedAsync(syllabusItemId, cancellationToken));
}

/// <summary>Editing and review of study materials. The reviewer or editor is always the authenticated user, never a request field.</summary>
[ApiController]
[Route("api/v1/admin/study-materials")]
[Authorize(Policy = PermissionCodes.ContentManage)]
public sealed class AdminStudyMaterialsController(IStudyMaterialService materials) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid? syllabusItemId, [FromQuery] string? status, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default) =>
        Ok(await materials.ListAsync(new StudyMaterialQuery(syllabusItemId, status, pageNumber, pageSize), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) => Ok(await materials.GetAsync(id, cancellationToken));

    [HttpPost("topics/{syllabusItemId:guid}")]
    public async Task<IActionResult> Create(Guid syllabusItemId, [FromBody] StudyMaterialInput input, CancellationToken cancellationToken)
    {
        var created = await materials.CreateAsync(syllabusItemId, input, AdminHttp.UserId(User), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>AI draft from content already approved for the topic. Needs both content and source permissions, because it reads private discovered content.</summary>
    [HttpPost("topics/{syllabusItemId:guid}/generate")]
    [Authorize(Policy = PermissionCodes.SourcesManage)]
    public async Task<IActionResult> Generate(Guid syllabusItemId, CancellationToken cancellationToken)
    {
        var created = await materials.GenerateDraftAsync(syllabusItemId, AdminHttp.UserId(User), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] StudyMaterialInput input, CancellationToken cancellationToken) =>
        Ok(await materials.UpdateAsync(id, input, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken) => Ok(await materials.SubmitAsync(id, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("{id:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken cancellationToken) => Ok(await materials.WithdrawAsync(id, AdminHttp.UserId(User), cancellationToken));

    [HttpPut("{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, [FromBody] StudyMaterialReviewRequest request, CancellationToken cancellationToken) =>
        Ok(await materials.ReviewAsync(id, request, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken) => Ok(await materials.PublishAsync(id, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("{id:guid}/unpublish")]
    public async Task<IActionResult> Unpublish(Guid id, CancellationToken cancellationToken) => Ok(await materials.UnpublishAsync(id, AdminHttp.UserId(User), cancellationToken));

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken) => Ok(await materials.ArchiveAsync(id, AdminHttp.UserId(User), cancellationToken));
}
