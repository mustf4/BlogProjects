public sealed class LaunchGate(ProcessTable table, ChainPolicy policy, PublisherCache publishers, ILogger<LaunchGate> logger)
{
    // Must stay well below the time the driver waits for a reply.
    private static readonly TimeSpan PublisherBudget = TimeSpan.FromMilliseconds(200);

    public LaunchVerdict OnProcessStarting(int processId, int parentProcessId, DateTimeOffset startTime, string imagePath)
    {
        string? publisher = publishers.TryGet(imagePath, PublisherBudget);
        ProcessRecord record = table.OnStarted(new ProcessInfo(new(processId, startTime), imagePath, publisher), parentProcessId);
        LaunchDecision decision = policy.Evaluate(record);

        if (decision.Verdict != LaunchVerdict.NoOpinion)
        {
            string chain = string.Join(" <- ", record.Ancestors.Select(a => Path.GetFileName(a.ImagePath)));
            logger.LogInformation("{Verdict}: {Image} <- {Chain}. {Reason}", decision.Verdict, imagePath, chain, decision.Reason);
        }

        // A blocked program never runs; let it leave the table like any exited process.
        if (decision.Verdict == LaunchVerdict.Block)
            table.OnExited(processId);

        return decision.Verdict;
    }
}
