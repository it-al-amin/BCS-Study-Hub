using System.ComponentModel.DataAnnotations;

namespace BCSStudyHub.Application.StudyMaterials;

public sealed record StudyMaterialSourceInput(Guid? DiscoveredContentId, [property: StringLength(500)] string? Citation);

public sealed record StudyMaterialInput(
    [property: Required, StringLength(200, MinimumLength = 3)] string Title,
    [property: Required, StringLength(20000, MinimumLength = 20)] string Body,
    IReadOnlyList<StudyMaterialSourceInput>? Sources);

public sealed record StudyMaterialReviewRequest(bool Approve, [property: StringLength(500)] string? Note);

public sealed record StudyMaterialSourceDto(Guid? DiscoveredContentId, string? Title, string? Url, string? SourceName, string? Citation);

public sealed record StudyMaterialDto(
    Guid Id,
    Guid SyllabusItemId,
    string TopicTitle,
    string SubjectName,
    string Title,
    string Body,
    string Origin,
    string Status,
    int Version,
    string? Model,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ReviewedAt,
    string? ReviewNote,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<StudyMaterialSourceDto> Sources);

/// <summary>What a learner sees: no review internals, no model or user ids.</summary>
public sealed record PublishedStudyMaterialDto(
    Guid Id, Guid SyllabusItemId, string TopicTitle, string Title, string Body, DateTimeOffset PublishedAt, IReadOnlyList<StudyMaterialSourceDto> Sources);

public sealed record StudyMaterialQuery(Guid? SyllabusItemId, string? Status, int PageNumber = 1, int PageSize = 25);

public sealed record StudyMaterialPage(IReadOnlyList<StudyMaterialDto> Items, int TotalCount, int PageNumber, int PageSize);

public interface IStudyMaterialService
{
    Task<StudyMaterialPage> ListAsync(StudyMaterialQuery query, CancellationToken cancellationToken);
    Task<StudyMaterialDto> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<StudyMaterialDto> CreateAsync(Guid syllabusItemId, StudyMaterialInput input, Guid userId, CancellationToken cancellationToken);
    Task<StudyMaterialDto> UpdateAsync(Guid id, StudyMaterialInput input, Guid userId, CancellationToken cancellationToken);

    /// <summary>Drafts notes with the AI from content a person has already approved for this topic. The result is a Draft with cited sources.</summary>
    Task<StudyMaterialDto> GenerateDraftAsync(Guid syllabusItemId, Guid userId, CancellationToken cancellationToken);

    Task<StudyMaterialDto> SubmitAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<StudyMaterialDto> WithdrawAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<StudyMaterialDto> ReviewAsync(Guid id, StudyMaterialReviewRequest request, Guid reviewerId, CancellationToken cancellationToken);
    Task<StudyMaterialDto> PublishAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<StudyMaterialDto> UnpublishAsync(Guid id, Guid userId, CancellationToken cancellationToken);
    Task<StudyMaterialDto> ArchiveAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    /// <summary>Learner view: Published materials only.</summary>
    Task<IReadOnlyList<PublishedStudyMaterialDto>> ListPublishedAsync(Guid syllabusItemId, CancellationToken cancellationToken);
}
