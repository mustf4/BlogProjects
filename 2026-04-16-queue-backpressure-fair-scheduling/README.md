# When the Queue Becomes the Bottleneck: Backpressure and Fair Scheduling in .NET

Code for [When the Queue Becomes the Bottleneck: Backpressure and Fair Scheduling in .NET](https://bytesavant.net/articles/queue-backpressure-fair-scheduling), published April 16, 2026.

The overload benchmark behind the article's measurements, and its results.

| File | What it is |
|---|---|
| `QueueBench/Queues.cs` | The queues compared: unbounded `ConcurrentQueue`, `BlockingCollection`, bounded channels that wait, drop the oldest item, or reject, and a round-robin queue per tenant. |
| `QueueBench/Program.cs` | Offers 1.5 times the consumers' capacity to each queue for 10 seconds and reports throughput, work completed within the deadline, latency, and memory. |
| `results/queue-results.txt` | The results from the article. |

## Run

```bash
dotnet run -c Release --project QueueBench
```

Takes about 90 seconds: nine runs of 10 seconds each.
