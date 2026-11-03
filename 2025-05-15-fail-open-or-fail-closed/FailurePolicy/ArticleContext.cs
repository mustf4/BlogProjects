// Not from the article: minimal definitions of what the article's code assumes, so that the project compiles.

// The agent's main verdict loop: answers the driver's requests until it is stopped.
public interface IVerdictLoop
{
    Task RunAsync(CancellationToken ct);
}
