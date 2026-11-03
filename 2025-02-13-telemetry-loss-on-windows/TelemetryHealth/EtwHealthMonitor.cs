using Microsoft.Diagnostics.Tracing.Session;

public sealed class EtwHealthMonitor(TraceEventSession session, IVisibilityReporter reporter) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        int lastLost = 0;

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // A session that no longer exists delivers nothing, and loses nothing either.
            if (!TraceEventSession.GetActiveSessionNames().Contains(session.SessionName))
            {
                reporter.Report("etw", VisibilityLevel.Blind, "The ETW session is no longer running");
                continue;
            }

            int lost = session.EventsLost;
            if (lost > lastLost)
                reporter.Report("etw", VisibilityLevel.Degraded, $"{lost - lastLost} ETW events lost in the last 10 seconds");
            lastLost = lost;
        }
    }
}
