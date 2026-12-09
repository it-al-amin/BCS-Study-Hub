namespace BCSStudyHub.Application.Practice;

/// <param name="Kind">"Mcq" or "Written".</param>
/// <param name="Requested">How many questions were asked for.</param>
/// <param name="Saved">How many Draft questions were created.</param>
/// <param name="Skipped">Replies that were malformed, claimed to be a past exam question, or repeated an existing question.</param>
public sealed record PracticeDraftResult(string Kind, int Requested, int Saved, int Skipped, IReadOnlyList<Guid> QuestionIds);

/// <summary>
/// Drafts practice questions from a published study material. Everything is saved as an ordinary Draft question through the
/// existing MCQ / Written services, so the usual rules apply: a person must verify the sources and publish it.
/// </summary>
public interface IPracticeDraftService
{
    Task<PracticeDraftResult> GenerateMcqDraftsAsync(Guid materialId, int count, Guid userId, CancellationToken cancellationToken);

    Task<PracticeDraftResult> GenerateWrittenDraftAsync(Guid materialId, Guid userId, CancellationToken cancellationToken);
}
