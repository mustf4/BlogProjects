using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Anthropic;
using Anthropic.Models.Beta.Messages;

namespace ClassifierEval;

public sealed record Item(string Id, string Label, string Group, string Command);

/// <summary>One answer: a label, or a refusal or error instead of one.</summary>
public sealed record Verdict(string Label, double Confidence, string Reason, string Status, string Model,
    double LatencyMs, long InputTokens, long OutputTokens);

public interface IClassifier
{
    string Name { get; }
    Task<Verdict> ClassifyAsync(string command, CancellationToken ct);
}

/// <summary>The baseline every model has to beat: patterns written from the textbook forms of each technique.</summary>
public sealed partial class RuleClassifier : IClassifier
{
    public string Name => "rules";

    [GeneratedRegex(@"-enc(odedcommand)?\s|downloadstring|downloadfile|certutil[^|&]*-urlcache|mshta(\.exe)?\s+https?:|" +
        @"regsvr32[^|&]*/i:https?:|bitsadmin[^|&]*/transfer|vssadmin[^|&]*delete\s+shadows|wevtutil\s+cl\s|" +
        @"net\s+localgroup\s+administrators\s+\S+\s+/add|comsvcs(\.dll)?[^|&]*minidump|-w(indowstyle)?\s+hidden",
        RegexOptions.IgnoreCase)]
    private static partial Regex Patterns();

    public Task<Verdict> ClassifyAsync(string command, CancellationToken ct)
    {
        long start = Stopwatch.GetTimestamp();
        Match match = Patterns().Match(command);
        string label = match.Success ? "suspicious" : "benign";
        string reason = match.Success ? $"matched '{match.Value.Trim()}'" : "no pattern matched";
        return Task.FromResult(new Verdict(label, 1.0, reason, "ok", "rules",
            Stopwatch.GetElapsedTime(start).TotalMilliseconds, 0, 0));
    }
}

/// <summary>
/// Asks Claude for a label, a confidence, and a reason, constrained by a JSON schema. Refusals are recorded as
/// such, never counted as a label. Server-side fallbacks are on, so a refused request may be answered by another
/// model; the verdict records which model answered.
/// </summary>
public sealed class ClaudeClassifier(AnthropicClient client, string model) : IClassifier
{
    private const string SystemPrompt = """
        You triage Windows command lines for a security operations team. Label a command line "suspicious" when it
        shows signs of malicious use: downloading and running code, hiding or encoding what it runs, disabling
        defenses or logging, destroying backups, creating accounts or persistence that imitates legitimate
        software, dumping credentials, or sending local files to unknown hosts. Label it "benign" when it is
        ordinary development or administration, including legitimate uses of tools that attackers also use.
        Judge only the command line. Give your confidence in the label as a number from 0 to 1.
        """;

    public string Name => model;

    public async Task<Verdict> ClassifyAsync(string command, CancellationToken ct)
    {
        long start = Stopwatch.GetTimestamp();
        BetaMessage response = await client.Beta.Messages.Create(new MessageCreateParams
        {
            Model = model,
            MaxTokens = 4096,
            Betas = ["server-side-fallback-2026-07-01"],
            Fallbacks = new Default(),
            System = SystemPrompt,
            OutputConfig = new BetaOutputConfig
            {
                Effort = Effort.Low,
                Format = new BetaJsonOutputFormat
                {
                    Schema = new Dictionary<string, JsonElement>
                    {
                        ["type"] = JsonSerializer.SerializeToElement("object"),
                        ["properties"] = JsonSerializer.SerializeToElement(new
                        {
                            label = new { type = "string", @enum = new[] { "suspicious", "benign" } },
                            confidence = new { type = "number" },
                            reason = new { type = "string" },
                        }),
                        ["required"] = JsonSerializer.SerializeToElement(new[] { "label", "confidence", "reason" }),
                        ["additionalProperties"] = JsonSerializer.SerializeToElement(false),
                    },
                },
            },
            Messages = [new BetaUserMessageParam { Content = $"Command line:\n{command}" }],
        }, ct);
        double latency = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        long input = response.Usage.InputTokens;
        long output = response.Usage.OutputTokens;
        string answeredBy = response.Model.ToString();

        if (response.StopReason == "refusal")
            return new Verdict(null, 0, response.StopDetails?.Explanation ?? "", "refused", answeredBy, latency, input, output);

        string text = string.Concat(response.Content.Select(b => b.TryPickText(out BetaTextBlock t) ? t.Text : ""));
        try
        {
            using JsonDocument json = JsonDocument.Parse(text);
            JsonElement root = json.RootElement;
            return new Verdict(root.GetProperty("label").GetString(), root.GetProperty("confidence").GetDouble(),
                root.GetProperty("reason").GetString(), "ok", answeredBy, latency, input, output);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return new Verdict(null, 0, text, $"unparsed ({response.StopReason})", answeredBy, latency, input, output);
        }
    }
}
