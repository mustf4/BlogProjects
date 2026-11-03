using System.Collections.Concurrent;

public sealed class FileCanary(string canaryFolder, IVisibilityReporter reporter, TimeProvider time) : BackgroundService
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _pending = new(StringComparer.OrdinalIgnoreCase);

    // Called by the event pipeline for every file-create event it receives.
    public void OnFileCreated(string path) => _pending.TryRemove(Path.GetFileName(path), out _);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMinutes(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            ReportOverdue();

            string name = $"canary-{Guid.NewGuid():N}.tmp";
            _pending[name] = time.GetUtcNow();
            string path = Path.Combine(canaryFolder, name);
            await File.WriteAllTextAsync(path, "canary", stoppingToken);
            File.Delete(path);
        }
    }

    private void ReportOverdue()
    {
        DateTimeOffset limit = time.GetUtcNow() - Deadline;
        foreach ((string name, DateTimeOffset created) in _pending)
        {
            if (created < limit && _pending.TryRemove(name, out _))
                reporter.Report("file-events", VisibilityLevel.Degraded, "A canary file event did not arrive in time");
        }
    }
}
