using System.Collections.Concurrent;

public enum VisibilityLevel { Full, Degraded, Blind }

public interface IVisibilityReporter
{
    void Report(string source, VisibilityLevel level, string reason);
}

public sealed class VisibilityTracker(TimeProvider time) : IVisibilityReporter
{
    // A degraded source returns to Full only after it has been quiet for a while.
    private static readonly TimeSpan RecoveryPeriod = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, (VisibilityLevel Level, string Reason, DateTimeOffset At)> _sources = new();

    public void Report(string source, VisibilityLevel level, string reason) =>
        _sources[source] = (level, reason, time.GetUtcNow());

    public VisibilityLevel Current(string source) =>
        _sources.TryGetValue(source, out (VisibilityLevel Level, string Reason, DateTimeOffset At) s) && time.GetUtcNow() - s.At < RecoveryPeriod ? s.Level : VisibilityLevel.Full;

    public VisibilityLevel Overall => _sources.Keys.Select(Current).DefaultIfEmpty(VisibilityLevel.Full).Max();
}
