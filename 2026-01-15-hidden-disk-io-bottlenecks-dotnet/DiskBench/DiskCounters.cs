using System.Diagnostics;

// Physical disk activity for the disk that holds a folder, read from the Windows performance counters.
// The raw value of "Disk Writes/sec" is a running total, so two samples give an exact count.
public sealed class DiskCounters : IDisposable
{
    private readonly PerformanceCounter _writes, _bytes, _latency;

    private DiskCounters(string instance)
    {
        _writes = new PerformanceCounter("PhysicalDisk", "Disk Writes/sec", instance, readOnly: true);
        _bytes = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", instance, readOnly: true);
        _latency = new PerformanceCounter("PhysicalDisk", "Avg. Disk sec/Write", instance, readOnly: true);
    }

    public static DiskCounters For(string folder)
    {
        string drive = Path.GetPathRoot(Path.GetFullPath(folder))!.TrimEnd('\\');          // "D:"
        string instance = new PerformanceCounterCategory("PhysicalDisk").GetInstanceNames()
            .Single(name => name.Split(' ').Contains(drive, StringComparer.OrdinalIgnoreCase));   // "3 D:"
        return new DiskCounters(instance);
    }

    public Sample Take() => new(_writes.NextSample(), _bytes.NextSample(), _latency.NextSample());

    public static (long Writes, long Bytes, double AverageWriteMs) Between(Sample start, Sample end) =>
        (end.Writes.RawValue - start.Writes.RawValue,
         end.Bytes.RawValue - start.Bytes.RawValue,
         CounterSample.Calculate(start.Latency, end.Latency) * 1000);

    public void Dispose()
    {
        _writes.Dispose();
        _bytes.Dispose();
        _latency.Dispose();
    }

    public readonly record struct Sample(CounterSample Writes, CounterSample Bytes, CounterSample Latency);
}
