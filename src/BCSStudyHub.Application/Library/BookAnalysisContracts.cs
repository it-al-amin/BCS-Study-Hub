namespace BCSStudyHub.Application.Library;

/// <param name="AllowExternalAi">Explicit consent to send excerpts of this book to the AI provider. Refused unless the rights basis permits it.</param>
/// <param name="UseOcr">Read pages with no text layer through the AI provider (needs <paramref name="AllowExternalAi"/>).</param>
public sealed record AnalyzeBookRequest(bool AllowExternalAi, bool UseOcr);

public sealed record BookChapterReviewRequest(bool Approve);

public sealed record BookChapterTopicDto(Guid SyllabusItemId, string TopicTitle, string SubjectName, int Confidence, string Rationale);

public sealed record BookChapterDraftDto(
    Guid Id, int Number, string Title, int? StartPage, int? EndPage, string? Summary, string Status, IReadOnlyList<BookChapterTopicDto> Topics);

public sealed record BookAnalysisDto(
    Guid Id, Guid ResourceId, string Status, string Method, int PageCount, int OcrPages, bool UsedAi, bool PageOffsetUnverified,
    DateTimeOffset CreatedAt, DateTimeOffset? AppliedAt, IReadOnlyList<BookChapterDraftDto> Chapters);

public interface IBookAnalysisService
{
    /// <summary>Proposes a chapter outline (and, if allowed, summaries and syllabus topics) for a shared book's PDF. Writes drafts only.</summary>
    Task<BookAnalysisDto> AnalyzeAsync(Guid resourceId, AnalyzeBookRequest request, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<BookAnalysisDto>> ListAsync(Guid resourceId, CancellationToken cancellationToken);
    Task<BookAnalysisDto> GetAsync(Guid analysisId, CancellationToken cancellationToken);
    Task<BookAnalysisDto> ReviewChapterAsync(Guid analysisId, Guid chapterId, bool approve, Guid reviewerId, CancellationToken cancellationToken);

    /// <summary>Writes the approved chapters (and their topic links) into the book. Refused if the book already has chapters.</summary>
    Task<BookAnalysisDto> ApplyAsync(Guid analysisId, Guid userId, CancellationToken cancellationToken);

    Task<BookAnalysisDto> DiscardAsync(Guid analysisId, Guid userId, CancellationToken cancellationToken);
}
