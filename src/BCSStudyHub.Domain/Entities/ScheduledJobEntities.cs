namespace BCSStudyHub.Domain.Entities;

public enum ScheduledJobRunStatus
{
    Running,
    Succeeded,

    /// <summary>The attempt failed; another attempt follows at <see cref="ScheduledJobRun.NextAttemptAt"/>.</summary>
    Failed,

    /// <summary>All attempts failed. The slot is closed; the next day's slot runs normally.</summary>
    Abandoned,
}

/// <summary>
/// One execution slot of a scheduled job (for example the 12:00 AM Asia/Dhaka source monitoring). The unique
/// (JobName, SlotDate) index is the database-backed lock: the instance that inserts the row owns the slot, so
/// several application instances never run the same slot twice. <see cref="Version"/> is a concurrency token that
/// guards retries and lease take-over.
/// </summary>
public sealed class ScheduledJobRun
{
    public Guid Id { get; set; }
    public string JobName { get; set; } = string.Empty;

    /// <summary>The Asia/Dhaka calendar date this slot belongs to.</summary>
    public DateOnly SlotDate { get; set; }

    public ScheduledJobRunStatus Status { get; set; } = ScheduledJobRunStatus.Running;
    public int Attempt { get; set; } = 1;

    /// <summary>True when the run started well after the slot opened (the application was offline or a retry ran late).</summary>
    public bool IsCatchUp { get; set; }

    public string LeaseOwner { get; set; } = string.Empty;
    public DateTimeOffset? LeaseExpiresAt { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public int ProcessedCount { get; set; }
    public int SkippedCount { get; set; }
    public string? Summary { get; set; }
    public string? Error { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}
