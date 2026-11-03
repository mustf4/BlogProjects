using System.Threading.Channels;

public interface IResponder
{
    Task RespondAsync(ProcessKey process, Verdict verdict, CancellationToken ct);
}

public sealed class BehaviorPipeline(BehaviorScorer scorer, IResponder responder, ILogger<BehaviorPipeline> logger)
    : BackgroundService
{
    // Bounded on purpose: a burst of events must never exhaust the service's memory.
    private readonly Channel<BehaviorEvent> _events = Channel.CreateBounded<BehaviorEvent>(
        new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });

    public ValueTask PublishAsync(BehaviorEvent e, CancellationToken ct) => _events.Writer.WriteAsync(e, ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (BehaviorEvent e in _events.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                Verdict verdict = scorer.Record(e);
                if (verdict != Verdict.Allow)
                    await responder.RespondAsync(e.Process, verdict, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One bad event must never stop the whole pipeline.
                logger.LogError(ex, "Failed to process an event for process {ProcessId}", e.Process.ProcessId);
            }
        }
    }
}
