using System.Collections.Concurrent;
using System.Text.Json;
using Anthropic;
using ClassifierEval;

// ClassifierEval run <data.jsonl> <rules|model id> [repeats] [results.json]
//   Classifies every item <repeats> times and reports accuracy with 95% intervals, run-to-run consistency,
//   refusals, latency, tokens, and the items it got wrong.
// ClassifierEval compare <baseline.json> <candidate.json>
//   Exits with 1 if the candidate misses a suspicious item the baseline caught: the regression gate for CI.
// The Claude client reads ANTHROPIC_API_KEY (or an `ant auth login` profile). Every model run costs money.
if (args.Length >= 3 && args[0] == "compare") return Compare(args[1], args[2]);
if (args.Length < 3 || args[0] != "run")
{
    Console.WriteLine("ClassifierEval run <data.jsonl> <rules|model id> [repeats] [results.json]");
    Console.WriteLine("ClassifierEval compare <baseline.json> <candidate.json>");
    return 1;
}

List<Item> items = File.ReadLines(args[1]).Where(l => l.Length > 0)
    .Select(l => JsonSerializer.Deserialize<Item>(l, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })).ToList();
IClassifier classifier = args[2] == "rules" ? new RuleClassifier() : new ClaudeClassifier(new AnthropicClient(), args[2]);
int repeats = args.Length > 3 ? int.Parse(args[3]) : 5;
string resultsPath = args.Length > 4 ? args[4] : $"results-{classifier.Name}.json";

// Every item, every repeat; a few requests in flight at once.
ConcurrentDictionary<(string Id, int Repeat), Verdict> verdicts = new ConcurrentDictionary<(string Id, int Repeat), Verdict>();
IEnumerable<(Item Item, int Repeat)> work = Enumerable.Range(0, repeats).SelectMany(r => items.Select(i => (i, r)));
await Parallel.ForEachAsync(work, new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (w, ct) =>
{
    Verdict verdict;
    try
    {
        verdict = await classifier.ClassifyAsync(w.Item.Command, ct);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        verdict = new Verdict(null, 0, ex.Message, $"error ({ex.GetType().Name})", classifier.Name, 0, 0, 0);
    }
    verdicts[(w.Item.Id, w.Repeat)] = verdict;
});

// Per item: the majority label over the repeats that produced one, and whether all repeats agreed.
Confusion majority = new Confusion();
List<double> runAccuracies = new List<double>();
List<string> mistakes = new List<string>();
int unanimous = 0;
foreach (Item item in items)
{
    List<Verdict> answers = Enumerable.Range(0, repeats).Select(r => verdicts[(item.Id, r)]).ToList();
    List<string> labels = answers.Where(a => a.Status == "ok").Select(a => a.Label).ToList();
    if (labels.Distinct().Count() == 1 && labels.Count == repeats) unanimous++;
    string vote = labels.Count == 0 ? "none"
        : labels.GroupBy(l => l).OrderByDescending(g => g.Count()).ThenBy(g => g.Key == "benign").First().Key;
    majority.Add(item.Label, vote);
    if (vote != item.Label)
        mistakes.Add($"  {item.Id} {item.Group,-9} expected {item.Label,-10} got {vote,-10} ({labels.Count(l => l == item.Label)}/{repeats} right) {Clip(answers[0].Reason, 90)}");
}
for (int r = 0; r < repeats; r++)
    runAccuracies.Add(items.Count(i => verdicts[(i.Id, r)].Label == i.Label) / (double)items.Count);

List<Verdict> all = verdicts.Values.ToList();
List<double> latencies = all.Where(v => v.Status == "ok").Select(v => v.LatencyMs).ToList();
Console.WriteLine($"{classifier.Name}: {items.Count} items x {repeats} repeats = {all.Count} calls");
Console.WriteLine($"  recall     {majority.Recall}   (suspicious caught, majority vote)");
Console.WriteLine($"  precision  {majority.Precision}");
Console.WriteLine($"  false pos. {majority.FalsePositiveRate}   (benign flagged)");
Console.WriteLine($"  accuracy   {majority.Accuracy}");
Console.WriteLine($"  per-run accuracy: min {runAccuracies.Min():P1}, max {runAccuracies.Max():P1}");
Console.WriteLine($"  unanimous items: {unanimous}/{items.Count}");
Console.WriteLine($"  statuses: {string.Join(", ", all.GroupBy(v => v.Status).Select(g => $"{g.Key} {g.Count()}"))}");
Console.WriteLine($"  answered by: {string.Join(", ", all.GroupBy(v => v.Model).Select(g => $"{g.Key} {g.Count()}"))}");
Console.WriteLine($"  latency p50 {Metrics.Percentile(latencies, 50):F0} ms, p95 {Metrics.Percentile(latencies, 95):F0} ms");
Console.WriteLine($"  tokens: {all.Sum(v => v.InputTokens):N0} in, {all.Sum(v => v.OutputTokens):N0} out");
Console.WriteLine(mistakes.Count == 0 ? "  no mistakes" : $"  mistakes ({mistakes.Count}):");
mistakes.ForEach(Console.WriteLine);

File.WriteAllText(resultsPath, JsonSerializer.Serialize(
    items.Select(i => new { i.Id, i.Label, Answers = Enumerable.Range(0, repeats).Select(r => verdicts[(i.Id, r)]).ToList() }),
    new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"  details: {resultsPath}");
return 0;

static int Compare(string baselinePath, string candidatePath)
{
    Dictionary<string, string> baseline = Votes(baselinePath);
    Dictionary<string, string> candidate = Votes(candidatePath);
    List<string> lost = baseline.Where(b => b.Value == "caught" && candidate.GetValueOrDefault(b.Key) != "caught")
        .Select(b => b.Key).ToList();
    Console.WriteLine(lost.Count == 0 ? "No regressions: every suspicious item the baseline caught is still caught."
        : $"REGRESSION: {lost.Count} suspicious item(s) no longer caught: {string.Join(", ", lost)}");
    return lost.Count == 0 ? 0 : 1;
}

// "caught" when the majority of a suspicious item's answers said suspicious.
static Dictionary<string, string> Votes(string path)
{
    using JsonDocument json = JsonDocument.Parse(File.ReadAllText(path));
    Dictionary<string, string> votes = new Dictionary<string, string>();
    foreach (JsonElement item in json.RootElement.EnumerateArray())
    {
        if (item.GetProperty("Label").GetString() != "suspicious") continue;
        JsonElement[] answers = item.GetProperty("Answers").EnumerateArray().ToArray();
        int flagged = answers.Count(a => a.GetProperty("Label").ValueKind == JsonValueKind.String && a.GetProperty("Label").GetString() == "suspicious");
        votes[item.GetProperty("Id").GetString()] = flagged * 2 > answers.Length ? "caught" : "missed";
    }
    return votes;
}

static string Clip(string text, int max) => string.IsNullOrEmpty(text) || text.Length <= max ? text : text[..(max - 1)] + "…";
