using System.Collections.Concurrent;

public enum BehaviorCategory { File, Process, Configuration, Network }

public enum Severity { Low = 1, Medium = 3, High = 8 }

public enum Verdict { Allow, Monitor, Block }

// Process IDs are reused, so a process is identified by its ID and its start time.
public readonly record struct ProcessKey(int ProcessId, DateTimeOffset StartTime);

public sealed record BehaviorEvent(ProcessKey Process, BehaviorCategory Category, Severity Severity, string Description);

public sealed record ScoringOptions
{
    // Placeholder values. Tune them on real telemetry from your own machines.
    public TimeSpan HalfLife { get; init; } = TimeSpan.FromMinutes(5);
    public double DiversityBonus { get; init; } = 0.5;
    public double MonitorThreshold { get; init; } = 10;
    public double BlockThreshold { get; init; } = 30;
}

public sealed class BehaviorScorer(ScoringOptions options, TimeProvider time)
{
    private readonly ConcurrentDictionary<ProcessKey, ProcessScore> _scores = new();

    // trustFactor comes from context: below 1 for established, signed software, above 1 for files with no history.
    public Verdict Record(BehaviorEvent e, double trustFactor = 1.0)
    {
        ProcessScore score = _scores.GetOrAdd(e.Process, _ => new ProcessScore());
        lock (score)
        {
            score.Decay(time.GetUtcNow(), options.HalfLife);
            score.Add(e.Category, (int)e.Severity * trustFactor);
            return Evaluate(score);
        }
    }

    // Call when the process exits, so state does not grow without limit.
    public void Forget(ProcessKey process) => _scores.TryRemove(process, out _);

    private Verdict Evaluate(ProcessScore score)
    {
        // Several kinds of evidence together weigh more than many events of one kind.
        double total = score.Total * (1 + options.DiversityBonus * Math.Max(0, score.ActiveCategories - 1));
        if (total >= options.BlockThreshold) return Verdict.Block;
        if (total >= options.MonitorThreshold) return Verdict.Monitor;
        return Verdict.Allow;
    }

    private sealed class ProcessScore
    {
        private readonly double[] _points = new double[Enum.GetValues<BehaviorCategory>().Length];
        private DateTimeOffset? _lastUpdate;

        public double Total => _points.Sum();
        public int ActiveCategories => _points.Count(p => p >= 0.5);

        public void Decay(DateTimeOffset now, TimeSpan halfLife)
        {
            if (_lastUpdate is { } last && now > last)
            {
                double factor = Math.Pow(0.5, (now - last) / halfLife);
                for (int i = 0; i < _points.Length; i++)
                    _points[i] *= factor;
            }
            _lastUpdate = now;
        }

        public void Add(BehaviorCategory category, double points) => _points[(int)category] += points;
    }
}
