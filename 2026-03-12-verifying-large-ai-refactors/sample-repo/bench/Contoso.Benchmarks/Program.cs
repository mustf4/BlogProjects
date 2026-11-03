using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Contoso.Pricing;

BenchmarkSwitcher.FromAssembly(typeof(PricingBenchmarks).Assembly).Run(args);

[MemoryDiagnoser]
public class PricingBenchmarks
{
    [Benchmark]
    public decimal Total() => PriceCalculator.Total(19.99m, 3, 15m);
}
