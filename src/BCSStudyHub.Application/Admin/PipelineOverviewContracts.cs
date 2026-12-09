namespace BCSStudyHub.Application.Admin;

public sealed record PipelineSourcesDto(int Total, int Enabled, int Verified, int Restricted, int NeedsAttention, int Failing, int NeverScanned);

public sealed record PipelineReviewQueuesDto(
    int DiscoveredContentPending,
    int TopicSuggestionsDraft,
    int StudyMaterialsInReview,
    int StudyMaterialsApprovedNotPublished,
    int McqDrafts,
    int WrittenDrafts,
    int BookAnalysesDraft);

public sealed record PipelineJobRunDto(string JobName, DateOnly SlotDate, string Status, int Attempt, bool IsCatchUp, DateTimeOffset StartedAt, DateTimeOffset? CompletedAt, int ProcessedCount, int SkippedCount, string? Error);

public sealed record PipelineAiDto(DateOnly Day, int CallsToday, long TokensToday, long DailyTokenBudget, int FailedCallsToday, long TokensLast7Days);

/// <summary>Counts and health only. It never carries content, prompts or person-level data.</summary>
public sealed record PipelineOverviewDto(
    DateTimeOffset GeneratedAt,
    PipelineSourcesDto Sources,
    PipelineReviewQueuesDto Queues,
    PipelineAiDto Ai,
    PipelineJobRunDto? LastJobRun,
    int JobRunsFailedLast7Days);

public interface IPipelineOverviewService
{
    Task<PipelineOverviewDto> GetAsync(CancellationToken cancellationToken);
}
