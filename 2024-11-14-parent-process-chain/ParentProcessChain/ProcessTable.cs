// Process IDs are reused, so a process is identified by its ID and its start time.
public readonly record struct ProcessKey(int ProcessId, DateTimeOffset StartTime);

// What the service knows about one process. Kept small, because lineages copy it.
public sealed record ProcessInfo(ProcessKey Key, string ImagePath, string? Publisher);

// Ancestors[0] is the parent, Ancestors[1] the grandparent, and so on.
public sealed record ProcessRecord(ProcessInfo Info, IReadOnlyList<ProcessInfo> Ancestors);

public sealed class ProcessTable(TimeProvider time, int depth = 3)
{
    // Exited processes stay visible briefly, because start and exit events can arrive slightly out of order.
    private static readonly TimeSpan ExitGracePeriod = TimeSpan.FromSeconds(30);

    private readonly Lock _lock = new();   // System.Threading.Lock, new in .NET 9. On .NET 8, use a private object.
    private readonly Dictionary<int, ProcessRecord> _byId = new();
    private readonly Queue<(ProcessKey Key, DateTimeOffset RemoveAt)> _exited = new();

    public ProcessRecord OnStarted(ProcessInfo info, int parentProcessId)
    {
        lock (_lock)
        {
            RemoveExpired();
            ProcessRecord record = new ProcessRecord(info, LineageOf(parentProcessId, info.Key.StartTime));
            _byId[info.Key.ProcessId] = record;
            return record;
        }
    }

    // For processes that were already running when the service started. Live events always win.
    public void AddExisting(ProcessInfo info, int parentProcessId)
    {
        lock (_lock)
            _byId.TryAdd(info.Key.ProcessId, new ProcessRecord(info, LineageOf(parentProcessId, info.Key.StartTime)));
    }

    public void OnExited(int processId)
    {
        lock (_lock)
        {
            if (_byId.TryGetValue(processId, out ProcessRecord? record))
                _exited.Enqueue((record.Info.Key, time.GetUtcNow() + ExitGracePeriod));
            RemoveExpired();
        }
    }

    private IReadOnlyList<ProcessInfo> LineageOf(int parentProcessId, DateTimeOffset childStart)
    {
        // A real parent always started before its child. Anything else means the ID was reused.
        if (!_byId.TryGetValue(parentProcessId, out ProcessRecord? parent) || parent.Info.Key.StartTime > childStart)
            return [];

        // Copy a short lineage, so the chain survives when its ancestors exit.
        return [parent.Info, .. parent.Ancestors.Take(depth - 1)];
    }

    private void RemoveExpired()
    {
        DateTimeOffset now = time.GetUtcNow();
        while (_exited.TryPeek(out (ProcessKey Key, DateTimeOffset RemoveAt) item) && item.RemoveAt <= now)
        {
            _exited.Dequeue();
            // The ID may already belong to a newer process; remove only the one that exited.
            if (_byId.TryGetValue(item.Key.ProcessId, out ProcessRecord? current) && current.Info.Key == item.Key)
                _byId.Remove(item.Key.ProcessId);
        }
    }
}
