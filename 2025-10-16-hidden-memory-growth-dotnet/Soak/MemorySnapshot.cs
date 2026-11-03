using System.Diagnostics;

// The numbers that are usually confused with each other, captured at one moment.
public readonly record struct MemorySnapshot(
    long TotalAllocated,     // everything ever allocated on the managed heap
    long GcHeap,             // managed heap after the last GC: live objects plus fragmentation
    long Fragmented,         // free space inside the managed heap after the last GC
    long LargeObjectHeap,    // LOH size after the last GC
    long Committed,          // memory the GC has committed from the OS
    long WorkingSet,         // physical memory currently mapped to the process
    long PrivateBytes,       // all private memory, managed and native
    int Gen2Collections)
{
    public static MemorySnapshot Capture()
    {
        GCMemoryInfo info = GC.GetGCMemoryInfo(GCKind.Any);
        using Process process = Process.GetCurrentProcess();
        return new(
            GC.GetTotalAllocatedBytes(),
            info.HeapSizeBytes,
            info.FragmentedBytes,
            info.GenerationInfo[3].SizeAfterBytes,   // 0-2 are the generations, 3 is the LOH, 4 the pinned object heap
            info.TotalCommittedBytes,
            process.WorkingSet64,
            process.PrivateMemorySize64,
            GC.CollectionCount(2));
    }
}
