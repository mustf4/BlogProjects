namespace ClassifierEval;

public sealed record Interval(double Value, double Low, double High)
{
    public override string ToString() => $"{Value:P1} [{Low:P1}, {High:P1}]";
}

public static class Metrics
{
    /// <summary>
    /// Wilson score interval for a proportion, 95% by default. Unlike the textbook "p ± 1.96·SE", it behaves at
    /// 0% and 100%, which is exactly where small evaluation sets end up.
    /// </summary>
    public static Interval Wilson(int successes, int trials, double z = 1.96)
    {
        if (trials == 0) return new Interval(double.NaN, 0, 1);
        double p = (double)successes / trials;
        double z2 = z * z;
        double center = (p + z2 / (2 * trials)) / (1 + z2 / trials);
        double margin = z * Math.Sqrt(p * (1 - p) / trials + z2 / (4.0 * trials * trials)) / (1 + z2 / trials);
        return new Interval(p, Math.Max(0, center - margin), Math.Min(1, center + margin));
    }

    public static double Percentile(IReadOnlyList<double> values, double percentile)
    {
        if (values.Count == 0) return double.NaN;
        List<double> sorted = values.OrderBy(v => v).ToList();
        double rank = percentile / 100.0 * (sorted.Count - 1);
        int lower = (int)Math.Floor(rank);
        int upper = (int)Math.Ceiling(rank);
        return sorted[lower] + (sorted[upper] - sorted[lower]) * (rank - lower);
    }
}

/// <summary>Counts with "suspicious" as the positive class: the thing the classifier exists to catch.</summary>
public sealed class Confusion
{
    public int TruePositive { get; private set; }
    public int FalseNegative { get; private set; }
    public int FalsePositive { get; private set; }
    public int TrueNegative { get; private set; }

    public void Add(string expected, string predicted)
    {
        bool positive = expected == "suspicious";
        bool flagged = predicted == "suspicious";
        if (positive && flagged) TruePositive++;
        else if (positive) FalseNegative++;
        else if (flagged) FalsePositive++;
        else TrueNegative++;
    }

    public Interval Recall => Metrics.Wilson(TruePositive, TruePositive + FalseNegative);
    public Interval Precision => Metrics.Wilson(TruePositive, TruePositive + FalsePositive);
    public Interval Accuracy => Metrics.Wilson(TruePositive + TrueNegative, TruePositive + FalseNegative + FalsePositive + TrueNegative);
    public Interval FalsePositiveRate => Metrics.Wilson(FalsePositive, FalsePositive + TrueNegative);
}
