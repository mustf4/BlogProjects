# Death by a Thousand Writes: Finding Hidden Disk I/O Bottlenecks in .NET Applications

Code for [Death by a Thousand Writes: Finding Hidden Disk I/O Bottlenecks in .NET Applications](https://bytesavant.net/articles/hidden-disk-io-bottlenecks-dotnet), published January 15, 2026.

The disk benchmark behind the article's measurements, and its results.

| File | What it is |
|---|---|
| `DiskBench/Program.cs` | Runs every scenario against a folder and reports throughput, latency, physical disk writes, and write amplification. |
| `DiskBench/Scenarios.cs` | Logging with three flush strategies, and SQLite inserts with four combinations of journal mode, synchronous setting, and batching. |
| `DiskBench/DiskCounters.cs` | Physical disk writes for the disk that holds the folder, from the Windows performance counters. |
| `results/disk-results.txt` | The results from the article, for an NVMe SSD (Samsung 980 PRO) and a hard disk (WD10EZEX). |

## Run

`DiskBench <empty folder on the disk to test>`:

```bash
dotnet run -c Release --project DiskBench -- D:/DiskBench-temp
```

Windows only. The benchmark leaves its files in the folder; delete it afterwards. The counters see every write to that disk, so run it while the disk is otherwise idle. The hard disk run takes about three minutes.
