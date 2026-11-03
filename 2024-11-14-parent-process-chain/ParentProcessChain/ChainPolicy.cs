public enum LaunchVerdict { NoOpinion, Allow, Block }

public sealed record LaunchDecision(LaunchVerdict Verdict, string Reason);

// A trusted launcher, identified by file name and verified publisher together.
public sealed record AncestorRequirement(string ImageName, string Publisher)
{
    public bool Matches(ProcessInfo process) =>
        string.Equals(Path.GetFileName(process.ImagePath), ImageName, StringComparison.OrdinalIgnoreCase)
        && string.Equals(process.Publisher, Publisher, StringComparison.Ordinal);
}

// ImageName may only start when one of AllowedLaunchers appears within MaxDepth levels above it.
public sealed record LaunchRule(
    string ImageName,
    IReadOnlyList<AncestorRequirement> AllowedLaunchers,
    int MaxDepth = 3,
    LaunchVerdict WhenChainUnknown = LaunchVerdict.Block);

public sealed class ChainPolicy(IReadOnlyList<LaunchRule> rules)
{
    public LaunchDecision Evaluate(ProcessRecord process)
    {
        // A real product identifies the program by its signature or hash; the file name keeps the sketch short.
        string name = Path.GetFileName(process.Info.ImagePath);
        LaunchRule? rule = rules.FirstOrDefault(r => string.Equals(r.ImageName, name, StringComparison.OrdinalIgnoreCase));
        if (rule is null)
            return new(LaunchVerdict.NoOpinion, "No launch rule for this program");

        if (process.Ancestors.Count == 0)
            return new(rule.WhenChainUnknown, "The parent chain is unknown");

        List<ProcessInfo> ancestors = process.Ancestors.Take(rule.MaxDepth).ToList();
        for (int level = 1; level <= ancestors.Count; level++)
        {
            ProcessInfo ancestor = ancestors[level - 1];
            if (rule.AllowedLaunchers.Any(l => l.Matches(ancestor)))
                return new(LaunchVerdict.Allow, $"Started by {Path.GetFileName(ancestor.ImagePath)}, {level} level(s) up");
        }

        return new(LaunchVerdict.Block, $"{name} was not started by an allowed launcher within {rule.MaxDepth} levels");
    }
}
