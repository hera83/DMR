using api.Managers.DmrIngest.Interfaces;

namespace api.BgWorkers;

/// <summary>
/// Runs the DMR ingest (<see cref="IDmrIngestManager.RunAsync"/>) once per fixed six-hour window starting
/// at 00:00, 06:00, 12:00 and 18:00 local time.
/// <list type="bullet">
/// <item>Already a successful run in the current window: sleep until the next boundary. The wait is
/// clock-aligned, so runs land on the boundaries instead of drifting.</item>
/// <item>Otherwise run now — so a restart that missed a boundary catches up right away. A failed run is
/// retried after <see cref="FailureRetryDelay"/> instead of blocking the rest of the window.</item>
/// </list>
/// Clock-aligned windows don't fit <see cref="PeriodicTimer"/>, so this uses <see cref="Task.Delay(TimeSpan, CancellationToken)"/>
/// (a deliberate deviation, see api/.claude/CLAUDE.md).
/// </summary>
public class DmrWorker(IServiceScopeFactory scopeFactory, ILogger<DmrWorker> logger) : BackgroundService
{
    private static readonly TimeSpan WindowLength = TimeSpan.FromHours(6);
    private static readonly TimeSpan FailureRetryDelay = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                TimeSpan delay;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var manager = scope.ServiceProvider.GetRequiredService<IDmrIngestManager>();

                    // First thing on every pass, so a dataset from before the search index or brand summary gets
                    // them right after a deploy, not at the next window. A no-op (two sqlite_master queries) once
                    // they are there.
                    await manager.EnsureIndexesAsync(stoppingToken);

                    if (await manager.HasSucceededSinceAsync(GetCurrentWindowStartLocal(DateTime.Now).ToUniversalTime(), stoppingToken))
                    {
                        delay = GetDelayUntilNextWindow();
                        logger.LogInformation("{Worker}: already succeeded in the current window; next run at {NextRunLocal:yyyy-MM-dd HH:mm} local.",
                            nameof(DmrWorker), DateTime.Now + delay);
                    }
                    else if (await manager.RunAsync(stoppingToken))
                    {
                        // Loop straight back: the check above now takes the "sleep until next boundary" branch.
                        continue;
                    }
                    else
                    {
                        delay = FailureRetryDelay;
                        logger.LogInformation("{Worker}: run did not succeed; retrying in {Delay}.", nameof(DmrWorker), delay);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Expected on shutdown.
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(DmrWorker));
                    delay = FailureRetryDelay;
                }

                await Task.Delay(delay, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Task.Delay throws when stoppingToken is cancelled.
        }
    }

    /// <summary>Floors the time of day to the nearest window boundary: 00:00, 06:00, 12:00 or 18:00.</summary>
    private static DateTime GetCurrentWindowStartLocal(DateTime now)
    {
        var windowsSinceMidnight = now.TimeOfDay.Ticks / WindowLength.Ticks;
        return now.Date + TimeSpan.FromTicks(windowsSinceMidnight * WindowLength.Ticks);
    }

    private static TimeSpan GetDelayUntilNextWindow()
    {
        var now = DateTime.Now;
        return GetCurrentWindowStartLocal(now) + WindowLength - now;
    }
}
