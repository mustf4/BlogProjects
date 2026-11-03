# The Memory Leak That Isn't: Understanding Hidden Memory Growth in .NET

Code for [The Memory Leak That Isn't: Understanding Hidden Memory Growth in .NET](https://bytesavant.net/articles/hidden-memory-growth-dotnet), published October 16, 2025.

The load test and the benchmark behind the article's measurements, and their results.

| File | What it is |
|---|---|
| `Soak/Program.cs` | Runs a report service under load, then idles, then forces a compacting collection, printing memory figures every 5 seconds. |
| `Soak/Workloads.cs` | The two report services: the naive first version, and the pooled one with a size-limited cache. |
| `Soak/MemorySnapshot.cs` | GC heap, fragmentation, large object heap, committed memory, working set, and private bytes at one moment. |
| `Bench/ReportBenchmarks.cs` | BenchmarkDotNet comparison of the two services, with allocations. |
| `results/soak-results.txt` | The six soak runs from the article: both services, under workstation GC, server GC with DATAS, and server GC without DATAS. |
| `results/benchmark-summary.txt` | The BenchmarkDotNet summary from the article. |

## Run

`Soak <naive|pooled> <seconds> <workers>`. The article used 45 seconds and 8 workers:

```powershell
dotnet run -c Release --project Soak -- naive 45 8

# Server GC; .NET 9 enables DATAS with it by default
$env:DOTNET_gcServer = '1'
dotnet run -c Release --project Soak -- naive 45 8

# Server GC without DATAS
$env:DOTNET_GCDynamicAdaptationMode = '0'
dotnet run -c Release --project Soak -- naive 45 8
Remove-Item Env:DOTNET_gcServer, Env:DOTNET_GCDynamicAdaptationMode

dotnet run -c Release --project Bench
```

Measured on an Intel Core i9-13900K with 64 GB of RAM, Windows 11, .NET 9.
