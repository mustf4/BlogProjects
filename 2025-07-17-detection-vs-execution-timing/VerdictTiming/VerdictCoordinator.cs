using System.Collections.Concurrent;
using System.Diagnostics.Metrics;

public enum Verdict { Allow, AllowPending, Block }

// Identifies file content: the volume, the file ID, and a stamp that changes on every write.
public readonly record struct FileIdentity(ulong VolumeSerial, ulong FileId, long ChangeStamp);

public interface IScanner
{
    // Caches its result when it finishes, and triggers remediation for files that were allowed as pending.
    Task<Verdict> ScanAsync(FileIdentity file);
}

public sealed class VerdictCoordinator(IScanner scanner, TimeProvider time, ILogger<VerdictCoordinator> logger)
{
    private static readonly Meter Meter = new("ByteSavant.Agent");
    private static readonly Histogram<double> Latency = Meter.CreateHistogram<double>("verdict.latency", unit: "ms");
    private static readonly Counter<long> Timeouts = Meter.CreateCounter<long>("verdict.timeouts");

    private readonly ConcurrentDictionary<FileIdentity, Lazy<Task<Verdict>>> _inFlight = new();

    public async Task<Verdict> DecideAsync(FileIdentity file, TimeSpan budget, FailureMode onTimeout, CancellationToken ct)
    {
        long started = time.GetTimestamp();

        // Fifty processes starting the same new file cause one scan, not fifty.
        Task<Verdict> scan = _inFlight.GetOrAdd(file, f => new Lazy<Task<Verdict>>(() => ScanOnceAsync(f))).Value;
        try
        {
            return await scan.WaitAsync(budget, time, ct);
        }
        catch (TimeoutException)
        {
            // The scan keeps running in the background; only this caller stops waiting.
            Timeouts.Add(1);
            logger.LogWarning("No verdict for {File} within {Budget} ms", file, budget.TotalMilliseconds);
            return onTimeout == FailureMode.FailOpen ? Verdict.AllowPending : Verdict.Block;
        }
        finally
        {
            Latency.Record(time.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    private async Task<Verdict> ScanOnceAsync(FileIdentity file)
    {
        try
        {
            return await scanner.ScanAsync(file);
        }
        finally
        {
            _inFlight.TryRemove(file, out _);
        }
    }
}
