public sealed class VerdictWorker(IVerdictLoop loop, ILogger<VerdictWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await loop.RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "The verdict loop failed");
            // A clean stop would report success and leave the machine unprotected.
            // Exiting with an error code lets the Service Control Manager apply its recovery actions.
            Environment.Exit(1);
        }
    }
}
