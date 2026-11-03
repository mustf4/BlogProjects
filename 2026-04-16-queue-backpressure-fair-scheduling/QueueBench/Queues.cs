using System.Collections.Concurrent;
using System.Threading.Channels;

// ArrivedAt is when the work was supposed to arrive, not when the queue accepted it.
// Measuring from there keeps a blocked producer from hiding the time spent waiting upstream.
public sealed record WorkItem(int Tenant, long ArrivedAt, byte[] Payload);

public interface IWorkQueue
{
    string Name { get; }
    int Count { get; }
    long Dropped { get; }                                   // accepted, then discarded by the queue
    ValueTask<bool> EnqueueAsync(WorkItem item);            // false: rejected, the caller gets an immediate answer
    ValueTask<WorkItem?> DequeueAsync(CancellationToken ct);
}

// Never says no and never waits. Under overload, the backlog and the latency grow without limit.
public sealed class UnboundedQueue : IWorkQueue
{
    private readonly ConcurrentQueue<WorkItem> _items = new();
    private readonly SemaphoreSlim _available = new(0);
    public string Name => "ConcurrentQueue, unbounded";
    public int Count => _items.Count;
    public long Dropped => 0;

    public ValueTask<bool> EnqueueAsync(WorkItem item)
    {
        _items.Enqueue(item);
        _available.Release();
        return ValueTask.FromResult(true);
    }

    public async ValueTask<WorkItem?> DequeueAsync(CancellationToken ct)
    {
        await _available.WaitAsync(ct);
        return _items.TryDequeue(out WorkItem? item) ? item : null;
    }
}

// Bounded, and blocks the producing thread when full. Consumers block a thread while waiting too.
public sealed class BlockingQueue(int capacity) : IWorkQueue
{
    private readonly BlockingCollection<WorkItem> _items = new(capacity);
    public string Name => $"BlockingCollection, capacity {capacity}";
    public int Count => _items.Count;
    public long Dropped => 0;
    public ValueTask<bool> EnqueueAsync(WorkItem item) => ValueTask.FromResult(_items.TryAdd(item, Timeout.Infinite));
    public ValueTask<WorkItem?> DequeueAsync(CancellationToken ct) => ValueTask.FromResult<WorkItem?>(_items.Take(ct));
}

public sealed class ChannelQueue : IWorkQueue
{
    private readonly Channel<WorkItem> _channel;
    private readonly BoundedChannelFullMode _mode;
    private readonly bool _rejectWhenFull;
    private long _dropped;

    // rejectWhenFull: TryWrite and answer "busy" instead of waiting. Otherwise the channel's FullMode applies.
    public ChannelQueue(int capacity, BoundedChannelFullMode mode, bool rejectWhenFull = false)
    {
        _mode = mode;
        _rejectWhenFull = rejectWhenFull;
        Name = rejectWhenFull ? $"Channel, capacity {capacity}, reject when full" : $"Channel, capacity {capacity}, {mode}";
        _channel = Channel.CreateBounded<WorkItem>(
            new BoundedChannelOptions(capacity) { FullMode = mode, SingleReader = false, SingleWriter = true },
            itemDropped: _ => Interlocked.Increment(ref _dropped));
    }

    public string Name { get; }
    public int Count => _channel.Reader.Count;
    public long Dropped => Interlocked.Read(ref _dropped);

    public async ValueTask<bool> EnqueueAsync(WorkItem item)
    {
        if (_rejectWhenFull)
            return _channel.Writer.TryWrite(item);
        await _channel.Writer.WriteAsync(item);              // Wait mode: asynchronous backpressure
        return true;
    }

    public async ValueTask<WorkItem?> DequeueAsync(CancellationToken ct) => await _channel.Reader.ReadAsync(ct);
}

// One bounded queue per tenant, served in rotation. A tenant that floods the service fills only its own queue.
public sealed class FairQueue : IWorkQueue
{
    private readonly ConcurrentQueue<WorkItem>[] _tenants;
    private readonly int _capacityPerTenant;
    private readonly SemaphoreSlim _available = new(0);
    private int _next;

    public FairQueue(int tenants, int capacityPerTenant)
    {
        _tenants = Enumerable.Range(0, tenants).Select(_ => new ConcurrentQueue<WorkItem>()).ToArray();
        _capacityPerTenant = capacityPerTenant;
    }

    public string Name => $"Round-robin per tenant, capacity {_capacityPerTenant} each, reject when full";
    public int Count => _tenants.Sum(t => t.Count);
    public long Dropped => 0;

    public ValueTask<bool> EnqueueAsync(WorkItem item)
    {
        ConcurrentQueue<WorkItem> queue = _tenants[item.Tenant];
        if (queue.Count >= _capacityPerTenant)                // approximate under concurrency, which is fine for a limit
            return ValueTask.FromResult(false);
        queue.Enqueue(item);
        _available.Release();
        return ValueTask.FromResult(true);
    }

    public async ValueTask<WorkItem?> DequeueAsync(CancellationToken ct)
    {
        await _available.WaitAsync(ct);
        while (true)                                          // the semaphore guarantees an item exists somewhere
        {
            int start = Interlocked.Increment(ref _next);
            for (int i = 0; i < _tenants.Length; i++)
                if (_tenants[(int)((uint)(start + i) % _tenants.Length)].TryDequeue(out WorkItem? item))
                    return item;
        }
    }
}
