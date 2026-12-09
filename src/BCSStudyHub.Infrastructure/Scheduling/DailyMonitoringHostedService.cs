using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BCSStudyHub.Infrastructure.Scheduling;

/// <summary>
/// Wakes up every few seconds and asks the coordinator to run today's slot if it still needs to. Polling (rather than
/// sleeping until midnight) is what gives start-up catch-up, retries, and lease take-over without extra code paths.
/// </summary>
internal sealed class DailyMonitoringHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<MonitoringSchedulerOptions> options,
    ILogger<DailyMonitoringHostedService> logger) : BackgroundService
{
    // Identifies this process in the lease column (120 characters); the random part keeps restarts on one host distinct.
    private readonly string instanceId = NewInstanceId();

    private static string NewInstanceId()
    {
        var id = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";
        return id.Length <= 120 ? id : id[^120..];
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogInformation("The daily monitoring scheduler is disabled on this instance.");
            return;
        }

        logger.LogInformation(
            "Daily monitoring scheduler started on {InstanceId}; runs at 12:00 AM Asia/Dhaka, checking every {PollSeconds} s.",
            instanceId, settings.PollSeconds);
        var delay = TimeSpan.FromSeconds(Math.Max(settings.PollSeconds, 5));
        while (!stoppingToken.IsCancellationRequested)
        {
            await TickAsync(stoppingToken);
            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    internal async Task<ScheduledRunOutcome?> TickAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var coordinator = scope.ServiceProvider.GetRequiredService<ScheduledJobCoordinator>();
            var job = scope.ServiceProvider.GetRequiredService<IScheduledJob>();
            return await coordinator.TryRunDueAsync(job, instanceId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception exception)
        {
            // A broken tick (for example the database being briefly unreachable) must not stop the scheduler.
            logger.LogError(exception, "The daily monitoring scheduler could not check today's slot and will retry.");
            return null;
        }
    }
}
