using Microsoft.Extensions.Time.Testing;
using Xunit;

public class BehaviorScorerTests
{
    private static readonly ProcessKey Process = new(1234, DateTimeOffset.UnixEpoch);

    [Fact]
    public void Evidence_spread_over_time_does_not_add_up_like_a_burst()
    {
        FakeTimeProvider time = new FakeTimeProvider();
        BehaviorScorer scorer = new BehaviorScorer(new ScoringOptions(), time);
        Verdict verdict = Verdict.Allow;

        for (int i = 0; i < 20; i++)
        {
            verdict = scorer.Record(new BehaviorEvent(Process, BehaviorCategory.File, Severity.Medium, "test"));
            time.Advance(TimeSpan.FromHours(1));
        }

        Assert.Equal(Verdict.Allow, verdict);
    }

    [Fact]
    public void Different_kinds_of_evidence_together_raise_the_verdict()
    {
        FakeTimeProvider time = new FakeTimeProvider();
        BehaviorScorer scorer = new BehaviorScorer(new ScoringOptions(), time);

        scorer.Record(new BehaviorEvent(Process, BehaviorCategory.File, Severity.Medium, "test"));
        scorer.Record(new BehaviorEvent(Process, BehaviorCategory.Configuration, Severity.Medium, "test"));
        Verdict verdict = scorer.Record(new BehaviorEvent(Process, BehaviorCategory.Network, Severity.Medium, "test"));

        Assert.Equal(Verdict.Monitor, verdict);
    }
}
