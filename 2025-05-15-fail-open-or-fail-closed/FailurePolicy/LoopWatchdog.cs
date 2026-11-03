using System.Collections.Concurrent;

public sealed class LoopWatchdog(TimeProvider time, ILogger<LoopWatchdog> logger) : BackgroundService
{
    private static readonly TimeSpan MaxSilence = TimeSpan.FromSeconds(60);
    private readonly ConcurrentDictionary<string, long> _beats = new();

    // Critical loops call this on every iteration, including when a wait for work times out,
    // so that an idle loop and a stuck loop look different.
    public void Beat(string loop) => _beats[loop] = time.GetTimestamp();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(10), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach ((string loop, long last) in _beats)
            {
                if (time.GetElapsedTime(last) > MaxSilence)
                {
                    logger.LogCritical("Loop {Loop} has made no progress for {Seconds} seconds", loop, MaxSilence.TotalSeconds);
                    Environment.FailFast($"Watchdog: {loop} is not making progress");
                }
            }
        }
    }
}
