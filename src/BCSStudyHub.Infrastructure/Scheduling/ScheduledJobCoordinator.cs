using BCSStudyHub.Application.Common;
using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Infrastructure.Scheduling;

internal enum ScheduledRunOutcomeKind
{
    /// <summary>The job ran and succeeded.</summary>
    Succeeded,

    /// <summary>The job ran and failed; another attempt is scheduled.</summary>
    Failed,

    /// <summary>The job failed and has used all its attempts; the slot is closed.</summary>
    Abandoned,

    /// <summary>Today's slot already finished (or was abandoned).</summary>
    AlreadyDone,

    /// <summary>Another instance is running today's slot and its lease is still valid.</summary>
    Busy,

    /// <summary>A failed attempt is waiting for its back-off to pass.</summary>
    WaitingForRetry,

    /// <summary>Another instance inserted today's slot row first, or took over the slot while this one tried.</summary>
    ClaimedElsewhere,

    /// <summary>The instance was shutting down mid-run; the lease will expire and another instance takes over.</summary>
    Interrupted,
}

internal sealed record ScheduledRunOutcome(ScheduledRunOutcomeKind Kind, ScheduledJobRun? Run);

/// <summary>
/// Runs a job once per Asia/Dhaka day, safely across several application instances.
/// <list type="bullet">
/// <item>The slot row (unique per job and day) is the database-backed lock: whoever inserts it owns the slot.</item>
/// <item>A lease with an expiry lets another instance take over a run whose owner crashed.</item>
/// <item>Retries and take-over are guarded by the row's <c>Version</c> concurrency token, so only one instance wins.</item>
/// <item>Only the latest slot is ever run. If the application was offline for days, one catch-up run happens at start-up.</item>
/// </list>
/// </summary>
internal sealed class ScheduledJobCoordinator(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider,
    IOptions<MonitoringSchedulerOptions> options,
    ILogger<ScheduledJobCoordinator> logger)
{
    private const int ErrorLimit = 500;
    private readonly MonitoringSchedulerOptions settings = options.Value;

    public async Task<ScheduledRunOutcome> TryRunDueAsync(IScheduledJob job, string instanceId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var slotDate = BangladeshTime.ToLocalDate(now);
        var slotStart = BangladeshTime.StartOf(slotDate);
        var lease = TimeSpan.FromMinutes(Math.Max(settings.LeaseMinutes, 1));

        var run = await dbContext.ScheduledJobRuns
            .SingleOrDefaultAsync(row => row.JobName == job.Name && row.SlotDate == slotDate, cancellationToken);

        if (run is null)
        {
            run = new ScheduledJobRun
            {
                Id = Guid.NewGuid(),
                JobName = job.Name,
                SlotDate = slotDate,
                Status = ScheduledJobRunStatus.Running,
                Attempt = 1,
                IsCatchUp = IsLate(now, slotStart),
                LeaseOwner = instanceId,
                LeaseExpiresAt = now + lease,
                StartedAt = now,
            };
            dbContext.ScheduledJobRuns.Add(run);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception)
            {
                // The unique (JobName, SlotDate) index rejected the insert: another instance owns this slot.
                dbContext.Entry(run).State = EntityState.Detached;
                logger.LogInformation(exception, "Slot {SlotDate} of {JobName} was claimed by another instance.", slotDate, job.Name);
                return new ScheduledRunOutcome(ScheduledRunOutcomeKind.ClaimedElsewhere, null);
            }
        }
        else
        {
            var decision = Decide(run, now);
            if (decision is not null)
            {
                return new ScheduledRunOutcome(decision.Value, run);
            }

            // A failed attempt whose back-off passed, or a running slot whose owner stopped renewing its lease: take it over.
            var crashed = run.Status == ScheduledJobRunStatus.Running;
            if (run.Attempt >= settings.MaxAttempts)
            {
                return await CloseAsync(run, crashed ? "The previous attempt never finished." : run.Error, now, cancellationToken);
            }

            run.Attempt++;
            run.Status = ScheduledJobRunStatus.Running;
            run.IsCatchUp = run.IsCatchUp || IsLate(now, slotStart);
            run.LeaseOwner = instanceId;
            run.LeaseExpiresAt = now + lease;
            run.StartedAt = now;
            run.NextAttemptAt = null;
            run.Version = Guid.NewGuid();
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogInformation("Slot {SlotDate} of {JobName} was taken over by another instance.", slotDate, job.Name);
                return new ScheduledRunOutcome(ScheduledRunOutcomeKind.ClaimedElsewhere, null);
            }
        }

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["JobName"] = job.Name,
            ["SlotDate"] = slotDate.ToString("yyyy-MM-dd"),
            ["Attempt"] = run.Attempt,
            ["InstanceId"] = instanceId,
        });
        logger.LogInformation(
            "Running {JobName} for {SlotDate} (attempt {Attempt}{CatchUp}).",
            job.Name, slotDate, run.Attempt, run.IsCatchUp ? ", catch-up" : string.Empty);
        return await ExecuteAsync(job, run, slotDate, cancellationToken);
    }

    private ScheduledRunOutcomeKind? Decide(ScheduledJobRun run, DateTimeOffset now) => run.Status switch
    {
        ScheduledJobRunStatus.Succeeded or ScheduledJobRunStatus.Abandoned => ScheduledRunOutcomeKind.AlreadyDone,
        ScheduledJobRunStatus.Running when run.LeaseExpiresAt is { } expires && expires > now => ScheduledRunOutcomeKind.Busy,
        ScheduledJobRunStatus.Failed when run.NextAttemptAt is { } next && next > now => ScheduledRunOutcomeKind.WaitingForRetry,
        _ => null,
    };

    private async Task<ScheduledRunOutcome> ExecuteAsync(
        IScheduledJob job, ScheduledJobRun run, DateOnly slotDate, CancellationToken cancellationToken)
    {
        var runId = run.Id;
        var attempt = run.Attempt;
        try
        {
            var result = await job.ExecuteAsync(new ScheduledJobContext(slotDate, attempt, timeProvider.GetUtcNow()), cancellationToken);
            run.Status = ScheduledJobRunStatus.Succeeded;
            run.CompletedAt = timeProvider.GetUtcNow();
            run.LeaseExpiresAt = null;
            run.NextAttemptAt = null;
            run.Error = null;
            run.ProcessedCount = result.Processed;
            run.SkippedCount = result.Skipped;
            run.Summary = Truncate(result.Summary, 500);
            run.Version = Guid.NewGuid();
            await dbContext.SaveChangesAsync(CancellationToken.None);
            logger.LogInformation(
                "{JobName} for {SlotDate} succeeded: {Processed} processed, {Skipped} skipped.",
                job.Name, slotDate, result.Processed, result.Skipped);
            return new ScheduledRunOutcome(ScheduledRunOutcomeKind.Succeeded, run);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("{JobName} for {SlotDate} was interrupted by shutdown; another instance takes over after the lease.", job.Name, slotDate);
            return new ScheduledRunOutcome(ScheduledRunOutcomeKind.Interrupted, run);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogWarning(exception, "{JobName} for {SlotDate} lost its lease to another instance; its result was not recorded.", job.Name, slotDate);
            return new ScheduledRunOutcome(ScheduledRunOutcomeKind.ClaimedElsewhere, null);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "{JobName} for {SlotDate} failed on attempt {Attempt}.", job.Name, slotDate, attempt);
            // Drop anything the failed job left half-tracked so it is not saved together with the failure record.
            dbContext.ChangeTracker.Clear();
            var failed = await dbContext.ScheduledJobRuns.SingleAsync(row => row.Id == runId, CancellationToken.None);
            return await RecordFailureAsync(failed, exception, CancellationToken.None);
        }
    }

    private async Task<ScheduledRunOutcome> RecordFailureAsync(ScheduledJobRun run, Exception exception, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        run.Error = Truncate($"{exception.GetType().Name}: {exception.Message}", ErrorLimit);
        run.LeaseExpiresAt = null;
        run.CompletedAt = now;
        var exhausted = run.Attempt >= settings.MaxAttempts;
        run.Status = exhausted ? ScheduledJobRunStatus.Abandoned : ScheduledJobRunStatus.Failed;
        run.NextAttemptAt = exhausted ? null : now + Backoff(run.Attempt);
        run.Version = Guid.NewGuid();
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new ScheduledRunOutcome(ScheduledRunOutcomeKind.ClaimedElsewhere, null);
        }

        if (exhausted)
        {
            logger.LogError("{JobName} for {SlotDate} was abandoned after {Attempt} attempts.", run.JobName, run.SlotDate, run.Attempt);
        }

        return new ScheduledRunOutcome(exhausted ? ScheduledRunOutcomeKind.Abandoned : ScheduledRunOutcomeKind.Failed, run);
    }

    private async Task<ScheduledRunOutcome> CloseAsync(ScheduledJobRun run, string? error, DateTimeOffset now, CancellationToken cancellationToken)
    {
        run.Status = ScheduledJobRunStatus.Abandoned;
        run.Error = Truncate(error, ErrorLimit);
        run.CompletedAt = now;
        run.LeaseExpiresAt = null;
        run.NextAttemptAt = null;
        run.Version = Guid.NewGuid();
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new ScheduledRunOutcome(ScheduledRunOutcomeKind.ClaimedElsewhere, null);
        }

        logger.LogError("{JobName} for {SlotDate} was abandoned after {Attempt} attempts.", run.JobName, run.SlotDate, run.Attempt);
        return new ScheduledRunOutcome(ScheduledRunOutcomeKind.Abandoned, run);
    }

    private TimeSpan Backoff(int failedAttempt)
    {
        var steps = settings.RetryBackoffMinutes is { Length: > 0 } configured ? configured : [5];
        return TimeSpan.FromMinutes(steps[Math.Min(failedAttempt - 1, steps.Length - 1)]);
    }

    private bool IsLate(DateTimeOffset now, DateTimeOffset slotStart) =>
        now - slotStart > TimeSpan.FromMinutes(settings.CatchUpGraceMinutes);

    private static string? Truncate(string? value, int max) =>
        value is null ? null : value.Length <= max ? value : value[..max];
}
