namespace BCSStudyHub.Application.Ai;

/// <summary>A single prompt/response call. Provider-neutral so Claude, OpenAI or Gemini can sit behind <see cref="IAiProvider"/>.</summary>
/// <param name="PdfDocument">Optional PDF sent with the prompt (used for OCR). Providers that cannot read PDFs must refuse it.</param>
/// <param name="ExtraInputTokens">Caller's estimate of the tokens the attachment costs, so the budget reservation covers it.</param>
public sealed record AiRequest(string Purpose, string System, string User, int MaxOutputTokens, byte[]? PdfDocument = null, int ExtraInputTokens = 0);

public sealed record AiResult(string Text, string Provider, string Model, int InputTokens, int OutputTokens);

/// <summary>Raised for provider failures. <see cref="Code"/> is safe to store and show; the message never includes keys or prompts.</summary>
public sealed class AiException(string code, string message, bool retryable = false) : Exception(message)
{
    public string Code { get; } = code;
    public bool Retryable { get; } = retryable;
}

public interface IAiProvider
{
    string Name { get; }
    string Model { get; }
    bool IsConfigured { get; }
    Task<AiResult> CompleteAsync(AiRequest request, CancellationToken cancellationToken);
}

public sealed record TopicSuggestionDto(
    Guid Id,
    Guid ContentId,
    Guid SyllabusItemId,
    string TopicTitle,
    string SubjectName,
    int Confidence,
    string Rationale,
    string Status,
    int ContentVersion,
    string Provider,
    string Model,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

public sealed record AiUsageSummaryDto(DateOnly Day, int Calls, long InputTokens, long OutputTokens, long DailyTokenBudget);

public sealed record TopicReviewRequest(bool Approve);

public interface ITopicClassificationService
{
    /// <summary>Asks the AI for topic suggestions and stores them as Draft. Replaces earlier Draft suggestions for the item; reviewed ones are kept.</summary>
    Task<IReadOnlyList<TopicSuggestionDto>> ClassifyAsync(Guid contentId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TopicSuggestionDto>> ListAsync(Guid contentId, CancellationToken cancellationToken);

    /// <summary>A person approves or rejects a Draft suggestion. Only Draft suggestions can be reviewed.</summary>
    Task<TopicSuggestionDto> ReviewAsync(Guid suggestionId, bool approve, Guid reviewerId, CancellationToken cancellationToken);

    Task<AiUsageSummaryDto> GetUsageTodayAsync(CancellationToken cancellationToken);
}
