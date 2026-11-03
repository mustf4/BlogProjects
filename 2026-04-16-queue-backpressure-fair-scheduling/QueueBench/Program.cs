using System.Diagnostics;
using System.Threading.Channels;

const int Consumers = 4;
TimeSpan serviceTime = TimeSpan.FromMicroseconds(250);    // 4 consumers x 4,000 items/s = 16,000 items/s of capacity
TimeSpan deadline = TimeSpan.FromMilliseconds(200);       // callers give up after this
TimeSpan duration = TimeSpan.FromSeconds(10);
int[] oneTenant = [100];
int[] threeTenants = [80, 10, 10];                   // tenant 0 sends 80% of the traffic

Console.WriteLine("queue|offered/s|accepted|rejected|dropped|completed/s|within deadline/s|p50 ms|p99 ms|max queued|live MB at end");
await Run(new UnboundedQueue(), 24_000, oneTenant);
await Run(new BlockingQueue(1_000), 24_000, oneTenant);
await Run(new ChannelQueue(1_000, BoundedChannelFullMode.Wait), 24_000, oneTenant);
await Run(new ChannelQueue(1_000, BoundedChannelFullMode.DropOldest), 24_000, oneTenant);
await Run(new ChannelQueue(1_000, BoundedChannelFullMode.Wait, rejectWhenFull: true), 24_000, oneTenant);
await Run(new ChannelQueue(10_000, BoundedChannelFullMode.Wait, rejectWhenFull: true), 24_000, oneTenant);
await Run(new ChannelQueue(10_000, BoundedChannelFullMode.Wait, rejectWhenFull: true), 24_000, oneTenant, skipExpired: true);

Console.WriteLine();
Console.WriteLine("queue|tenant|share|offered/s|rejected %|p50 ms|p99 ms");
await Run(new ChannelQueue(1_000, BoundedChannelFullMode.Wait, rejectWhenFull: true), 19_200, threeTenants, perTenant: true);
await Run(new FairQueue(tenants: 3, capacityPerTenant: 300), 19_200, threeTenants, perTenant: true);

async Task Run(IWorkQueue queue, double offeredPerSecond, int[] shares, bool skipExpired = false, bool perTenant = false)
{
    GC.Collect();
    int tenants = shares.Length;
    List<double>[] latencies = Enumerable.Range(0, tenants).Select(_ => new List<double>()).ToArray();
    long[] offered = new long[tenants];
    long[] rejected = new long[tenants];
    long accepted = 0, maxQueued = 0;
    using CancellationTokenSource stop = new CancellationTokenSource();
    long start = Stopwatch.GetTimestamp();

    Task[] consumers = Enumerable.Range(0, Consumers).Select(_ => Task.Factory.StartNew(async () =>
    {
        try
        {
            while (true)
            {
                if (await queue.DequeueAsync(stop.Token) is not { } item)
                    continue;
                if (skipExpired && Stopwatch.GetElapsedTime(item.ArrivedAt) + serviceTime > deadline)
                    continue;                                 // cannot finish before the caller gives up: do not start it
                Work(serviceTime);
                double latency = Stopwatch.GetElapsedTime(item.ArrivedAt).TotalMilliseconds;
                lock (latencies[item.Tenant])
                    latencies[item.Tenant].Add(latency);
            }
        }
        catch (OperationCanceledException) { }
    }, TaskCreationOptions.LongRunning).Unwrap()).ToArray();

    Task producer = Task.Factory.StartNew(async () =>
    {
        long n = 0;
        while (Stopwatch.GetElapsedTime(start) < duration)
        {
            long due = (long)(Stopwatch.GetElapsedTime(start).TotalSeconds * offeredPerSecond);
            for (; n < due && Stopwatch.GetElapsedTime(start) < duration; n++)
            {
                int tenant = TenantOf(n, shares);
                long arrivedAt = start + (long)(n / offeredPerSecond * Stopwatch.Frequency);
                offered[tenant]++;
                if (await queue.EnqueueAsync(new WorkItem(tenant, arrivedAt, new byte[1024])))
                    accepted++;
                else
                    rejected[tenant]++;
            }
            Thread.Sleep(1);
        }
    }, TaskCreationOptions.LongRunning).Unwrap();

    while (Stopwatch.GetElapsedTime(start) < duration)
    {
        maxQueued = Math.Max(maxQueued, queue.Count);
        await Task.Delay(100);
    }
    long liveAtEnd = GC.GetTotalMemory(forceFullCollection: true);   // what is still referenced, queued items included
    stop.Cancel();
    await Task.WhenAny(producer, Task.Delay(1000));        // a blocked producer may never finish; that is the point
    await Task.WhenAll(consumers);

    double seconds = duration.TotalSeconds;
    double[] all = latencies.SelectMany(l => l).Order().ToArray();
    if (!perTenant)
    {
        Console.WriteLine($"{queue.Name}{(skipExpired ? ", skip expired" : "")}|{offeredPerSecond:F0}|{accepted}|{rejected.Sum()}|{queue.Dropped}|{all.Length / seconds:F0}|" +
            $"{all.Count(l => l <= deadline.TotalMilliseconds) / seconds:F0}|{P(all, 0.50):F0}|{P(all, 0.99):F0}|{maxQueued}|{liveAtEnd / 1048576}");
        return;
    }
    for (int t = 0; t < tenants; t++)
    {
        double[] sorted = latencies[t].Order().ToArray();
        Console.WriteLine($"{queue.Name}|{(char)('A' + t)}|{shares[t]}%|{offeredPerSecond * shares[t] / 100:F0}|" +
            $"{100.0 * rejected[t] / Math.Max(1, offered[t]):F1}|{P(sorted, 0.50):F0}|{P(sorted, 0.99):F0}");
    }
}

static int TenantOf(long n, int[] shares)
{
    int slot = (int)(n % 100);
    for (int t = 0; t < shares.Length; t++)
    {
        if (slot < shares[t]) return t;
        slot -= shares[t];
    }
    return 0;
}

static double P(double[] sorted, double p) => sorted.Length == 0 ? double.NaN : sorted[(int)Math.Ceiling(p * sorted.Length) - 1];

static void Work(TimeSpan duration)
{
    long until = Stopwatch.GetTimestamp() + (long)(duration.TotalSeconds * Stopwatch.Frequency);
    while (Stopwatch.GetTimestamp() < until)
        Thread.SpinWait(20);
}
