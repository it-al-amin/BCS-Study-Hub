namespace BCSStudyHub.Infrastructure.Scheduling;

public static class MonitoringJobNames
{
    public const string DailySourceMonitoring = "daily-source-monitoring";
}

public sealed class MonitoringSchedulerOptions
{
    public const string SectionName = "Monitoring:Scheduler";

    /// <summary>Turns the daily scheduler off, for example on instances that should only serve the API.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>How often each instance checks whether today's slot still needs to run. This is also what makes start-up catch-up work.</summary>
    public int PollSeconds { get; set; } = 60;

    /// <summary>How long an instance owns a running slot. A crashed instance's slot is taken over after the lease expires.</summary>
    public int LeaseMinutes { get; set; } = 15;

    public int MaxAttempts { get; set; } = 3;

    /// <summary>Wait before attempt 2, 3, ... The last value repeats if there are more attempts than entries.</summary>
    public int[] RetryBackoffMinutes { get; set; } = [5, 15, 60];

    /// <summary>A run that starts later than this after local midnight is recorded as a catch-up run.</summary>
    public int CatchUpGraceMinutes { get; set; } = 15;
}

/// <summary>What a scheduled job is told about the slot it runs for.</summary>
internal sealed record ScheduledJobContext(DateOnly SlotDate, int Attempt, DateTimeOffset Now);

internal sealed record ScheduledJobResult(int Processed, int Skipped, string? Summary);

/// <summary>
/// A unit of work the coordinator runs once per slot. The job holds the business logic only; the coordinator owns
/// timing, locking, retries and persistence, so neither knows about the other's internals.
/// </summary>
internal interface IScheduledJob
{
    string Name { get; }

    Task<ScheduledJobResult> ExecuteAsync(ScheduledJobContext context, CancellationToken cancellationToken);
}
