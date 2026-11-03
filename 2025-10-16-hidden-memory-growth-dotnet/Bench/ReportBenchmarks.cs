using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Microsoft.Extensions.Caching.Memory;

BenchmarkRunner.Run<ReportBenchmarks>();

[MemoryDiagnoser]
public class ReportBenchmarks
{
    private readonly Request _request = new(Tenant: 1, Report: 1, PayloadSize: 256_000, Seed: 42);
    private readonly NaiveReportService _naive = new();
    private readonly PooledReportService _pooled = new(new MemoryCache(new MemoryCacheOptions { SizeLimit = 32 * 1024 * 1024 }));

    [Benchmark(Baseline = true)]
    public int Naive() => _naive.Handle(_request);

    [Benchmark]
    public int Pooled() => _pooled.Handle(_request);
}
