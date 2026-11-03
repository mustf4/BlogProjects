using System.Diagnostics;

// Usage: DiskBench <empty folder on the disk to test>
string folder = Path.GetFullPath(args[0]);
Directory.CreateDirectory(folder);
using DiskCounters disk = DiskCounters.For(folder);

Scenario[] scenarios =
[
    new LogFlushToDiskPerLine(),
    new LogAutoFlushPerLine(),
    new LogGroupCommit(),
    new SqliteInserts("DELETE", "FULL", batchSize: 1),
    new SqliteInserts("WAL", "FULL", batchSize: 1),
    new SqliteInserts("WAL", "NORMAL", batchSize: 1),
    new SqliteInserts("WAL", "NORMAL", batchSize: 100),
];

Console.WriteLine("scenario|ops|seconds|ops/s|p50 ms|p99 ms|disk writes|disk writes/s|disk MB|write amplification|avg disk write ms");
foreach (Scenario scenario in scenarios)
{
    scenario.Prepare(folder);
    Thread.Sleep(2000);                              // let earlier activity settle
    double[] latencies = new double[scenario.Operations];

    DiskCounters.Sample before = disk.Take();
    Stopwatch total = Stopwatch.StartNew();
    for (int i = 0; i < scenario.Operations; i++)
    {
        long started = Stopwatch.GetTimestamp();
        scenario.Operation(i);
        latencies[i] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }
    scenario.Complete();
    total.Stop();
    scenario.Dispose();                              // closing files is part of the cost
    Thread.Sleep(5000);                              // include writes the OS performs later on our behalf
    DiskCounters.Sample after = disk.Take();

    (long writes, long bytes, double averageWriteMs) = DiskCounters.Between(before, after);
    Array.Sort(latencies);
    double Percentile(double p) => latencies[(int)Math.Ceiling(p * latencies.Length) - 1];
    double seconds = total.Elapsed.TotalSeconds;
    Console.WriteLine($"{scenario.Name}|{scenario.Operations}|{seconds:F2}|{scenario.Operations / seconds:F0}|" +
        $"{Percentile(0.50):F3}|{Percentile(0.99):F3}|{writes}|{writes / seconds:F0}|{bytes / 1048576.0:F1}|" +
        $"{(double)bytes / scenario.LogicalBytes:F1}|{averageWriteMs:F2}");
}
