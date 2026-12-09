using BCSStudyHub.Application.Admin;
using BCSStudyHub.Application.Common;
using BCSStudyHub.Application.ContentSources;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Admin;
using BCSStudyHub.Infrastructure.Crawling;
using BCSStudyHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BCSStudyHub.Infrastructure.ContentSources;

/// <summary>Records a reviewer's decision about a source and checks its robots.txt. Enabling is still done through the source service.</summary>
internal sealed class SourceVerificationService(
    ApplicationDbContext dbContext,
    IHttpContextAccessor accessor,
    TimeProvider timeProvider,
    RobotsService robots) : ISourceVerificationService
{
    public async Task<ContentSourceDto> SetVerificationAsync(
        Guid id, ContentSourceVerificationRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        AdminAudit.Validate(request);
        var source = await FindAsync(id, cancellationToken);
        var status = Enum.Parse<ContentSourceVerificationStatus>(request.Status, true);
        var now = timeProvider.GetUtcNow();

        if (!string.IsNullOrWhiteSpace(request.RobotsPolicy))
        {
            source.RobotsPolicy = Enum.Parse<RobotsPolicy>(request.RobotsPolicy, true);
            source.RobotsCheckedAt = now;
        }

        if (status == ContentSourceVerificationStatus.Verified)
        {
            if (source.Status == ContentSourceStatus.Archived)
            {
                throw new AdminException(StatusCodes.Status409Conflict, "Source archived", "Restore the source before verifying it.");
            }

            if (!SourceVerificationRules.RobotsPermitsCrawling(source.RobotsPolicy))
            {
                throw new AdminException(
                    StatusCodes.Status409Conflict,
                    "Robots check required",
                    $"A source can only be verified when its robots.txt finding is Allowed or Absent (currently {source.RobotsPolicy}). Run the robots check first.");
            }

            source.VerificationStatus = ContentSourceVerificationStatus.Verified;
            source.LastVerifiedAt = now;
            source.VerifiedById = actorId;
        }
        else
        {
            // Unverified or Restricted: the source is switched off and cannot be scanned until it is reviewed again.
            source.VerificationStatus = status;
            source.LastVerifiedAt = status == ContentSourceVerificationStatus.Restricted ? now : null;
            source.VerifiedById = status == ContentSourceVerificationStatus.Restricted ? actorId : null;
            source.IsEnabled = false;
        }

        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            source.Notes = AppendNote(source.Notes, $"[{now:yyyy-MM-dd} {status}] {request.Note.Trim()}");
        }

        source.UpdatedAt = now;
        AdminAudit.Add(dbContext, accessor, actorId, $"contentsource.verification.{status.ToString().ToLowerInvariant()}", nameof(ContentSource), id.ToString());
        await dbContext.SaveChangesAsync(cancellationToken);
        return ContentSourceService.ToDto(source, now);
    }

    public async Task<RobotsCheckResultDto> CheckRobotsAsync(Guid id, Guid actorId, CancellationToken cancellationToken)
    {
        var source = await FindAsync(id, cancellationToken);
        var inspection = await robots.InspectAsync(new Uri(source.BaseUrl), cancellationToken);
        var now = timeProvider.GetUtcNow();
        source.RobotsPolicy = inspection.Policy;
        source.RobotsCheckedAt = now;
        source.UpdatedAt = now;

        // A finding that no longer permits crawling takes the source out of service straight away.
        if (!SourceVerificationRules.RobotsPermitsCrawling(inspection.Policy) && source.IsEnabled)
        {
            source.IsEnabled = false;
        }

        AdminAudit.Add(dbContext, accessor, actorId, "contentsource.robots.check", nameof(ContentSource), id.ToString());
        await dbContext.SaveChangesAsync(cancellationToken);
        return new RobotsCheckResultDto(inspection.Policy.ToString(), now, inspection.Detail, inspection.CrawlDelaySeconds);
    }

    private async Task<ContentSource> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.ContentSources.SingleOrDefaultAsync(source => source.Id == id, cancellationToken)
        ?? throw new AdminException(StatusCodes.Status404NotFound, "Source not found", "The content source does not exist.");

    /// <summary>Keeps the review history in the notes field, within its column limit (oldest entries are dropped first).</summary>
    private static string AppendNote(string? existing, string entry)
    {
        const int limit = 2000;
        var combined = string.IsNullOrWhiteSpace(existing) ? entry : $"{existing}\n{entry}";
        return combined.Length <= limit ? combined : combined[^limit..];
    }
}

internal sealed class MonitoringRunService(ApplicationDbContext dbContext) : IMonitoringRunService
{
    public async Task<PagedResponse<ScheduledJobRunDto>> ListRunsAsync(
        string? jobName, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var page = new PageRequest(pageNumber, pageSize);
        var runs = dbContext.ScheduledJobRuns.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(jobName))
        {
            runs = runs.Where(run => run.JobName == jobName);
        }

        var total = await runs.LongCountAsync(cancellationToken);
        var rows = await runs.OrderByDescending(run => run.SlotDate).ThenByDescending(run => run.StartedAt)
            .Skip(page.Offset).Take(page.EffectivePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResponse<ScheduledJobRunDto>(
            rows.Select(run => new ScheduledJobRunDto(
                run.Id, run.JobName, run.SlotDate, run.Status.ToString(), run.Attempt, run.IsCatchUp,
                run.LeaseOwner, run.StartedAt, run.CompletedAt, run.NextAttemptAt, run.ProcessedCount, run.SkippedCount,
                run.Summary, run.Error)).ToList(),
            page.EffectivePageNumber, page.EffectivePageSize, total);
    }
}
