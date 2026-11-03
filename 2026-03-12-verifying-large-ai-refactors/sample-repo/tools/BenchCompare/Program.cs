using System.Globalization;
using System.Text.Json;

// Usage: BenchCompare <base results folder> <head results folder> [allowed slowdown in percent, default 10]
// Reads BenchmarkDotNet JSON reports (run with --exporters json) and fails when the head is slower or allocates more.
Dictionary<string, Result?> baseline = Load(args[0]);
Dictionary<string, Result?> current = Load(args[1]);
double allowedSlowdown = (args.Length > 2 ? double.Parse(args[2], CultureInfo.InvariantCulture) : 10) / 100;
bool failed = false;

Console.WriteLine("| Benchmark | Base | Head | Time | Allocated (base → head) | Verdict |");
Console.WriteLine("|---|---|---|---|---|---|");
foreach ((string name, Result? head) in current.OrderBy(r => r.Key))
{
    bool inBaseline = baseline.TryGetValue(name, out Result? @base);
    if (head is null || (inBaseline && @base is null))
    {
        Console.WriteLine($"| {name} | | | | | did not run: check the BenchmarkDotNet log |");
        failed = true;
        continue;
    }
    if (@base is null)
    {
        Console.WriteLine($"| {name} | – | {Format(head.MeanNs)} | new | {head.Allocated} B | new |");
        continue;
    }
    double change = head.MeanNs / @base.MeanNs - 1;
    bool slower = change > allowedSlowdown;                                 // time is noisy: allow a margin
    bool allocates = head.Allocated > @base.Allocated * 1.01 + 8;           // allocations are nearly exact: almost no margin
    failed |= slower || allocates;
    Console.WriteLine($"| {name} | {Format(@base.MeanNs)} | {Format(head.MeanNs)} | {change:+0.0%;-0.0%} | " +
        $"{@base.Allocated} B → {head.Allocated} B | {(slower || allocates ? "regression" : "ok")} |");
}
foreach (string missing in baseline.Keys.Except(current.Keys))
    Console.WriteLine($"| {missing} | | | removed | | check that this was intended |");
return failed ? 1 : 0;

// A benchmark that failed to build or run has no statistics; it maps to null and fails the comparison.
static Dictionary<string, Result?> Load(string folder) =>
    Directory.EnumerateFiles(folder, "*-report-full*.json", SearchOption.AllDirectories)
        .SelectMany(file => JsonDocument.Parse(File.ReadAllText(file)).RootElement.GetProperty("Benchmarks").EnumerateArray())
        .ToDictionary(
            b => b.GetProperty("FullName").GetString()!,
            b => b.GetProperty("Statistics").ValueKind == JsonValueKind.Object
                ? new Result(
                    b.GetProperty("Statistics").GetProperty("Mean").GetDouble(),
                    b.TryGetProperty("Memory", out JsonElement memory) ? memory.GetProperty("BytesAllocatedPerOperation").GetInt64() : 0)
                : null);

static string Format(double ns) => ns switch
{
    >= 1_000_000 => $"{ns / 1_000_000:F2} ms",
    >= 1_000 => $"{ns / 1_000:F2} µs",
    _ => $"{ns:F1} ns",
};

sealed record Result(double MeanNs, long Allocated);
