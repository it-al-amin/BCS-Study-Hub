using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.ContentSources;
using BCSStudyHub.Infrastructure.Persistence;
using BCSStudyHub.Infrastructure.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BCSStudyHub.Infrastructure.Crawling;

internal sealed record ScanPlan(int Queued, int NotVerified, int RobotsBlocked, int ManualOnly, int AlreadyQueued, int NotDue)
{
    public int Skipped => NotVerified + RobotsBlocked + ManualOnly + AlreadyQueued + NotDue;

    public string Summary =>
        $"Queued {Queued} scan(s); skipped {Skipped} (not verified {NotVerified}, robots {RobotsBlocked}, manual-only {ManualOnly}, already queued {AlreadyQueued}, not due {NotDue}).";
}

/// <summary>
/// Decides which sources get a scan today and queues them. It does not fetch anything: the scan worker does that, one
/// source at a time, so a failing source cannot stop the others.
/// </summary>
internal sealed class SourceScanPlanner(ApplicationDbContext dbContext, TimeProvider timeProvider, ILogger<SourceScanPlanner> logger)
{
    /// <summary>A source scanned a little under its interval ago is still due, so a daily source keeps its daily rhythm despite drift.</summary>
    private static readonly TimeSpan DueTolerance = TimeSpan.FromHours(2);

    public async Task<ScanPlan> EnqueueDueScansAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var sources = await dbContext.ContentSources.AsNoTracking()
            .Where(source => source.IsEnabled && source.Status == ContentSourceStatus.Active)
            .OrderBy(source => source.Priority).ThenBy(source => source.Name)
            .ToListAsync(cancellationToken);
        var open = (await dbContext.ContentSourceScans.AsNoTracking()
                .Where(scan => scan.Status == ContentScanStatus.Queued || scan.Status == ContentScanStatus.Running)
                .Select(scan => scan.SourceId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        int queued = 0, notVerified = 0, robotsBlocked = 0, manualOnly = 0, alreadyQueued = 0, notDue = 0;
        foreach (var source in sources)
        {
            if (!SourceVerificationRules.IsVerifiedNow(source, now))
            {
                // Enabled before verification existed (or the review expired): never scheduled until someone reviews it.
                notVerified++;
                logger.LogWarning("Source {Source} is enabled but not verified; the daily job skips it.", source.Name);
            }
            else if (!SourceVerificationRules.RobotsPermitsCrawling(source.RobotsPolicy))
            {
                robotsBlocked++;
                logger.LogWarning("Source {Source} is skipped: robots finding is {RobotsPolicy}.", source.Name, source.RobotsPolicy);
            }
            else if (source.ExtractionMethod == ContentExtractionMethod.ManualOnly)
            {
                manualOnly++;
            }
            else if (open.Contains(source.Id))
            {
                alreadyQueued++;
            }
            else if (!IsDue(source, now))
            {
                notDue++;
            }
            else
            {
                dbContext.ContentSourceScans.Add(new ContentSourceScan
                {
                    Id = Guid.NewGuid(),
                    SourceId = source.Id,
                    Trigger = ContentScanTrigger.Scheduled,
                    Status = ContentScanStatus.Queued,
                    RequestedAt = now,
                });
                queued++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        var plan = new ScanPlan(queued, notVerified, robotsBlocked, manualOnly, alreadyQueued, notDue);
        logger.LogInformation("Source monitoring plan: {Summary}", plan.Summary);
        return plan;
    }

    private static bool IsDue(ContentSource source, DateTimeOffset now) =>
        source.LastScanAt is not { } last || now - last >= TimeSpan.FromMinutes(source.ScanIntervalMinutes) - DueTolerance;
}

/// <summary>Adapts the planner to the scheduler: the scheduler only knows "run this job once per day".</summary>
internal sealed class SourceMonitoringJob(SourceScanPlanner planner) : IScheduledJob
{
    public string Name => MonitoringJobNames.DailySourceMonitoring;

    public async Task<ScheduledJobResult> ExecuteAsync(ScheduledJobContext context, CancellationToken cancellationToken)
    {
        var plan = await planner.EnqueueDueScansAsync(cancellationToken);
        return new ScheduledJobResult(plan.Queued, plan.Skipped, plan.Summary);
    }
}
