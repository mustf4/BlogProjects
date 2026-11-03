using System.Diagnostics;
using System.Runtime;
using Microsoft.Extensions.Caching.Memory;

// Usage: Soak <naive|pooled> <seconds> <workers>
string mode = args[0];
int seconds = int.Parse(args[1]);
int workers = int.Parse(args[2]);

IReportService service = mode == "naive"
    ? new NaiveReportService()
    : new PooledReportService(new MemoryCache(new MemoryCacheOptions { SizeLimit = 32 * 1024 * 1024 }));

long handled = 0;
using CancellationTokenSource stop = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
Task[] load = Enumerable.Range(0, workers).Select(worker => Task.Factory.StartNew(() =>
{
    Random random = new Random(worker);
    while (!stop.IsCancellationRequested)
    {
        // 50 tenants x 20 reports = 1,000 distinct cache keys.
        service.Handle(new Request(random.Next(50), random.Next(20), random.Next(100_000, 400_000), random.Next()));
        Interlocked.Increment(ref handled);
    }
}, TaskCreationOptions.LongRunning)).ToArray();

Console.WriteLine($"mode={mode} gc={(GCSettings.IsServerGC ? "server" : "workstation")} workers={workers}");
Console.WriteLine("phase,seconds,handled,allocatedMB,heapMB,fragmentedMB,lohMB,committedMB,workingSetMB,privateMB,gen2");
Stopwatch clock = Stopwatch.StartNew();
void Print(string phase)
{
    MemorySnapshot s = MemorySnapshot.Capture();
    static long Mb(long bytes) => bytes / (1024 * 1024);
    Console.WriteLine($"{phase},{clock.Elapsed.TotalSeconds:F0},{Interlocked.Read(ref handled)},{Mb(s.TotalAllocated)},{Mb(s.GcHeap)},{Mb(s.Fragmented)},{Mb(s.LargeObjectHeap)},{Mb(s.Committed)},{Mb(s.WorkingSet)},{Mb(s.PrivateBytes)},{s.Gen2Collections}");
}

while (!Task.WaitAll(load, TimeSpan.FromSeconds(5)))
    Print("load");
Print("load");

// The load is over. Nothing allocates, so nothing triggers a GC, and the memory stays where it is.
Thread.Sleep(TimeSpan.FromSeconds(10));
Print("idle");

// A full, compacting collection shows how much of it was really live.
GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
Thread.Sleep(TimeSpan.FromSeconds(2));
Print("compacted");
GC.KeepAlive(service);
