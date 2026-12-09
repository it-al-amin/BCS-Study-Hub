using BCSStudyHub.Application.Admin;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Ai;
using BCSStudyHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BCSStudyHub.Infrastructure.Admin;

public sealed class PipelineOverviewService(ApplicationDbContext db, AiCallRunner runner, TimeProvider clock) : IPipelineOverviewService
{
    public async Task<PipelineOverviewDto> GetAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();

        var sources = db.ContentSources.AsNoTracking();
        var sourceDto = new PipelineSourcesDto(
            await sources.CountAsync(cancellationToken),
            await sources.CountAsync(source => source.IsEnabled, cancellationToken),
            await sources.CountAsync(source => source.VerificationStatus == ContentSourceVerificationStatus.Verified, cancellationToken),
            await sources.CountAsync(source => source.VerificationStatus == ContentSourceVerificationStatus.Restricted, cancellationToken),
            await sources.CountAsync(source => source.IsEnabled && source.Health == ContentSourceHealth.NeedsAttention, cancellationToken),
            await sources.CountAsync(source => source.IsEnabled && source.Health == ContentSourceHealth.Failing, cancellationToken),
            await sources.CountAsync(source => source.IsEnabled && source.Health == ContentSourceHealth.NeverScanned, cancellationToken));

        var queues = new PipelineReviewQueuesDto(
            await db.DiscoveredContents.AsNoTracking().CountAsync(content => content.Status == DiscoveredContentStatus.PendingReview, cancellationToken),
            await db.ContentTopicSuggestions.AsNoTracking().CountAsync(suggestion => suggestion.Status == AiSuggestionStatus.Draft, cancellationToken),
            await db.StudyMaterials.AsNoTracking().CountAsync(material => material.Status == StudyMaterialStatus.InReview, cancellationToken),
            await db.StudyMaterials.AsNoTracking().CountAsync(material => material.Status == StudyMaterialStatus.Approved, cancellationToken),
            await db.McqQuestions.AsNoTracking().CountAsync(question => question.Status == McqContentStatus.Draft, cancellationToken),
            await db.WrittenQuestions.AsNoTracking().CountAsync(question => question.Status == WrittenQuestionStatus.Draft, cancellationToken),
            await db.BookAnalyses.AsNoTracking().CountAsync(analysis => analysis.Status == BookAnalysisStatus.Draft, cancellationToken));

        var usage = await runner.GetUsageTodayAsync(cancellationToken);
        var today = usage.Day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var weekStart = new DateTimeOffset(today, TimeSpan.Zero).AddDays(-6);
        var failedToday = await db.AiUsageRecords.AsNoTracking()
            .CountAsync(record => record.CreatedAt >= today && !record.Succeeded && record.ErrorCode != "pending", cancellationToken);
        var weekRows = await db.AiUsageRecords.AsNoTracking().Where(record => record.CreatedAt >= weekStart)
            .Select(record => new { record.InputTokens, record.OutputTokens }).ToListAsync(cancellationToken);
        var ai = new PipelineAiDto(usage.Day, usage.Calls, usage.InputTokens + usage.OutputTokens, usage.DailyTokenBudget, failedToday,
            weekRows.Sum(row => (long)row.InputTokens + row.OutputTokens));

        var last = await db.ScheduledJobRuns.AsNoTracking().OrderByDescending(run => run.StartedAt).FirstOrDefaultAsync(cancellationToken);
        var failedRuns = await db.ScheduledJobRuns.AsNoTracking()
            .CountAsync(run => run.StartedAt >= now.AddDays(-7) && (run.Status == ScheduledJobRunStatus.Failed || run.Status == ScheduledJobRunStatus.Abandoned), cancellationToken);

        return new PipelineOverviewDto(
            now, sourceDto, queues, ai,
            last is null ? null : new PipelineJobRunDto(last.JobName, last.SlotDate, last.Status.ToString(), last.Attempt, last.IsCatchUp, last.StartedAt, last.CompletedAt, last.ProcessedCount, last.SkippedCount, Shorten(last.Error)),
            failedRuns);
    }

    private static string? Shorten(string? error) => error is { Length: > 300 } ? error[..300] : error;
}
