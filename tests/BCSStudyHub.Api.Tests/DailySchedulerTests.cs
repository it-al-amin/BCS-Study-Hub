using BCSStudyHub.Domain.Entities;
using BCSStudyHub.Infrastructure.Crawling;
using BCSStudyHub.Infrastructure.Persistence;
using BCSStudyHub.Infrastructure.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Api.Tests;

/// <summary>The 12:00 AM Asia/Dhaka scheduler: one run per day, catch-up, retries, and safe behaviour across instances.</summary>
public sealed class DailySchedulerTests : IDisposable
{
    private sealed class StubJob(Func<ScheduledJobContext, Task<ScheduledJobResult>>? run = null) : IScheduledJob
    {
        public string Name => "test-job";
        public int Calls { get; private set; }

        public Task<ScheduledJobResult> ExecuteAsync(ScheduledJobContext context, CancellationToken cancellationToken)
        {
            Calls++;
            return run is null ? Task.FromResult(new ScheduledJobResult(3, 1, "ok")) : run(context);
        }
    }

    private readonly string store = Guid.NewGuid().ToString();
    private readonly ApplicationDbContext dbContext;
    // 00:02 on 9 December in Dhaka (UTC+6) is 18:02 on 8 December UTC: an on-time run.
    private readonly FixedTimeProvider clock = new(new DateTimeOffset(2026, 12, 8, 18, 2, 0, TimeSpan.Zero));
    private readonly MonitoringSchedulerOptions settings = new();
    private readonly ScheduledJobCoordinator coordinator;

    public DailySchedulerTests()
    {
        dbContext = Open();
        coordinator = Create(dbContext);
    }

    private ApplicationDbContext Open() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(store).Options);

    private ScheduledJobCoordinator Create(ApplicationDbContext context) =>
        new(context, clock, Options.Create(settings), NullLogger<ScheduledJobCoordinator>.Instance);

    [Fact]
    public async Task RunsOnceForTheDhakaDayAndRecordsTheRun()
    {
        var job = new StubJob();
        var first = await coordinator.TryRunDueAsync(job, "instance-a", default);
        var second = await coordinator.TryRunDueAsync(job, "instance-a", default);

        Assert.Equal(ScheduledRunOutcomeKind.Succeeded, first.Kind);
        Assert.Equal(ScheduledRunOutcomeKind.AlreadyDone, second.Kind);
        Assert.Equal(1, job.Calls);

        var run = await dbContext.ScheduledJobRuns.AsNoTracking().SingleAsync();
        Assert.Equal(new DateOnly(2026, 12, 9), run.SlotDate);
        Assert.Equal(ScheduledJobRunStatus.Succeeded, run.Status);
        Assert.Equal(1, run.Attempt);
        Assert.False(run.IsCatchUp);
        Assert.Equal("instance-a", run.LeaseOwner);
        Assert.Equal(clock.Now, run.StartedAt);
        Assert.Equal(clock.Now, run.CompletedAt);
        Assert.Equal((3, 1, "ok"), (run.ProcessedCount, run.SkippedCount, run.Summary));
        Assert.Null(run.Error);
    }

    [Fact]
    public async Task TheDayChangesAtMidnightInDhakaNotUtc()
    {
        var job = new StubJob();
        clock.Now = new DateTimeOffset(2026, 12, 8, 17, 59, 59, TimeSpan.Zero); // 23:59:59 on 8 December in Dhaka
        await coordinator.TryRunDueAsync(job, "a", default);
        clock.Now = new DateTimeOffset(2026, 12, 8, 18, 0, 0, TimeSpan.Zero); // 00:00:00 on 9 December in Dhaka
        await coordinator.TryRunDueAsync(job, "a", default);

        Assert.Equal(
            [new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 9)],
            await dbContext.ScheduledJobRuns.AsNoTracking().OrderBy(run => run.SlotDate).Select(run => run.SlotDate).ToListAsync());
        Assert.Equal(2, job.Calls);
    }

    [Fact]
    public async Task StartingLateRunsTheMissedSlotOnceAsACatchUp()
    {
        // The application was off at midnight (and for days before): it comes up at 09:30 Dhaka time.
        clock.Now = new DateTimeOffset(2026, 12, 9, 3, 30, 0, TimeSpan.Zero);
        var job = new StubJob();
        var outcome = await coordinator.TryRunDueAsync(job, "a", default);

        Assert.Equal(ScheduledRunOutcomeKind.Succeeded, outcome.Kind);
        var run = await dbContext.ScheduledJobRuns.AsNoTracking().SingleAsync();
        Assert.True(run.IsCatchUp);
        Assert.Equal(new DateOnly(2026, 12, 9), run.SlotDate); // Only the latest slot: earlier missed days are not replayed.
        Assert.Equal(1, job.Calls);
    }

    [Fact]
    public async Task AFailedRunIsRetriedWithBackoffAndAbandonedAfterTheLastAttempt()
    {
        var job = new StubJob(_ => throw new InvalidOperationException("database timeout"));

        var first = await coordinator.TryRunDueAsync(job, "a", default);
        Assert.Equal(ScheduledRunOutcomeKind.Failed, first.Kind);
        Assert.Equal(clock.Now.AddMinutes(5), first.Run!.NextAttemptAt);
        Assert.Contains("InvalidOperationException: database timeout", first.Run.Error);

        // Too early: the back-off has not passed, so the job does not run.
        Assert.Equal(ScheduledRunOutcomeKind.WaitingForRetry, (await coordinator.TryRunDueAsync(job, "a", default)).Kind);
        Assert.Equal(1, job.Calls);

        clock.Now = clock.Now.AddMinutes(5);
        var second = await coordinator.TryRunDueAsync(job, "b", default);
        Assert.Equal((ScheduledRunOutcomeKind.Failed, 2), (second.Kind, second.Run!.Attempt));
        Assert.Equal(clock.Now.AddMinutes(15), second.Run.NextAttemptAt);

        clock.Now = clock.Now.AddMinutes(15);
        var third = await coordinator.TryRunDueAsync(job, "a", default);
        Assert.Equal(ScheduledRunOutcomeKind.Abandoned, third.Kind);
        Assert.Equal(3, third.Run!.Attempt);
        Assert.Null(third.Run.NextAttemptAt);

        clock.Now = clock.Now.AddHours(2);
        Assert.Equal(ScheduledRunOutcomeKind.AlreadyDone, (await coordinator.TryRunDueAsync(job, "a", default)).Kind);
        Assert.Equal(3, job.Calls);

        // The next day starts a fresh slot with a fresh attempt counter.
        clock.Now = clock.Now.AddDays(1);
        var nextDay = await coordinator.TryRunDueAsync(job, "a", default);
        Assert.Equal((ScheduledRunOutcomeKind.Failed, 1), (nextDay.Kind, nextDay.Run!.Attempt));
        Assert.Equal(4, job.Calls);
        Assert.Equal(2, await dbContext.ScheduledJobRuns.CountAsync());
    }

    [Fact]
    public async Task ARetryThatSucceedsClosesTheSlot()
    {
        var attempts = 0;
        var job = new StubJob(_ => ++attempts == 1 ? throw new TimeoutException("slow") : Task.FromResult(new ScheduledJobResult(2, 0, "fine")));

        await coordinator.TryRunDueAsync(job, "a", default);
        clock.Now = clock.Now.AddMinutes(6);
        var retry = await coordinator.TryRunDueAsync(job, "a", default);

        Assert.Equal(ScheduledRunOutcomeKind.Succeeded, retry.Kind);
        var run = await dbContext.ScheduledJobRuns.AsNoTracking().SingleAsync();
        Assert.Equal((2, ScheduledJobRunStatus.Succeeded, null), (run.Attempt, run.Status, run.Error));
    }

    [Fact]
    public async Task ARunningSlotIsNotStartedTwiceButIsTakenOverOnceItsLeaseExpires()
    {
        dbContext.ScheduledJobRuns.Add(new ScheduledJobRun
        {
            Id = Guid.NewGuid(), JobName = "test-job", SlotDate = new DateOnly(2026, 12, 9),
            Status = ScheduledJobRunStatus.Running, Attempt = 1, LeaseOwner = "crashed-instance",
            LeaseExpiresAt = clock.Now.AddMinutes(10), StartedAt = clock.Now,
        });
        await dbContext.SaveChangesAsync();
        var job = new StubJob();

        Assert.Equal(ScheduledRunOutcomeKind.Busy, (await coordinator.TryRunDueAsync(job, "b", default)).Kind);
        Assert.Equal(0, job.Calls);

        clock.Now = clock.Now.AddMinutes(11); // The lease ran out: its owner never finished.
        var outcome = await coordinator.TryRunDueAsync(job, "b", default);
        Assert.Equal(ScheduledRunOutcomeKind.Succeeded, outcome.Kind);
        Assert.Equal((2, "b"), (outcome.Run!.Attempt, outcome.Run.LeaseOwner));
    }

    [Fact]
    public async Task AnInstanceThatLosesItsLeaseDoesNotOverwriteTheNewOwner()
    {
        using var other = Open();
        var job = new StubJob(async _ =>
        {
            // While this instance works, another one takes the slot over and records its own state.
            var row = await other.ScheduledJobRuns.SingleAsync();
            row.LeaseOwner = "instance-b";
            row.Version = Guid.NewGuid();
            await other.SaveChangesAsync();
            return new ScheduledJobResult(9, 9, "late");
        });

        var outcome = await coordinator.TryRunDueAsync(job, "instance-a", default);

        Assert.Equal(ScheduledRunOutcomeKind.ClaimedElsewhere, outcome.Kind);
        var stored = await other.ScheduledJobRuns.AsNoTracking().SingleAsync();
        Assert.Equal((ScheduledJobRunStatus.Running, "instance-b", 0), (stored.Status, stored.LeaseOwner, stored.ProcessedCount));
    }

    [Fact]
    public async Task AFailedJobDoesNotLeaveHalfDoneWorkBehind()
    {
        var job = new StubJob(_ =>
        {
            dbContext.ContentSourceScans.Add(new ContentSourceScan
            {
                Id = Guid.NewGuid(), Source = new ContentSource { Id = Guid.NewGuid(), Name = "S", BaseUrl = "https://s.example.org/" },
                Status = ContentScanStatus.Queued, RequestedAt = clock.Now,
            });
            throw new InvalidOperationException("boom");
        });

        var outcome = await coordinator.TryRunDueAsync(job, "a", default);

        Assert.Equal(ScheduledRunOutcomeKind.Failed, outcome.Kind);
        Assert.Empty(await Open().ContentSourceScans.ToListAsync());
        Assert.Single(await Open().ScheduledJobRuns.ToListAsync());
    }

    [Fact]
    public async Task TheHostedServiceTickRunsTheJobThroughDependencyInjectionAndSurvivesFailures()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(settings));
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton<ILogger<ScheduledJobCoordinator>>(NullLogger<ScheduledJobCoordinator>.Instance);
        services.AddScoped(_ => Open());
        services.AddScoped<ScheduledJobCoordinator>();
        var job = new StubJob();
        services.AddSingleton<IScheduledJob>(job);
        using var provider = services.BuildServiceProvider();
        var service = new DailyMonitoringHostedService(
            provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(settings), NullLogger<DailyMonitoringHostedService>.Instance);

        Assert.Equal(ScheduledRunOutcomeKind.Succeeded, (await service.TickAsync(default))!.Kind);
        Assert.Equal(ScheduledRunOutcomeKind.AlreadyDone, (await service.TickAsync(default))!.Kind);

        // A tick that cannot even resolve its services is logged, not thrown, so the scheduler keeps running.
        var broken = new DailyMonitoringHostedService(
            new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            Options.Create(settings), NullLogger<DailyMonitoringHostedService>.Instance);
        Assert.Null(await broken.TickAsync(default));
    }

    public void Dispose() => dbContext.Dispose();
}
