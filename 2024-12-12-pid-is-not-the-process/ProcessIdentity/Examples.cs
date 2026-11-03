using System.Diagnostics;

// The short examples from the article, wrapped in methods so that they compile. The statements themselves are unchanged.
// Alert and IsSuspicious are not from the article: they stand in for the driver's alert and the service's own classification.
internal static class Examples
{
    private sealed record Alert(int ProcessId, DateTime StartTimeUtc);

    private static bool IsSuspicious(string? path) => path is not null;

    // The race: the process ID is resolved twice.
    private static void TerminateById(Alert alert)
    {
        // Looks reasonable, but the ID is resolved more than once.
        Process process = Process.GetProcessById(alert.ProcessId);     // which process is this, right now?
        if (IsSuspicious(process.MainModule?.FileName))            // checks one process...
            Process.GetProcessById(alert.ProcessId).Kill();        // ...and may terminate a different one
    }

    // The fix: one handle, checked against the creation time from the alert, used for everything.
    private static void TerminateByIdentity(Alert alert)
    {
        // The alert carries the ID and the creation time that the driver reported.
        using ProcessIdentity? target = ProcessIdentity.TryOpen(alert.ProcessId, alert.StartTimeUtc, Native.PROCESS_TERMINATE);
        if (target is null)
            return;   // the process is gone, and its ID may already belong to someone else

        if (IsSuspicious(target.ImagePath))
            target.Terminate(exitCode: 1);
    }

    // "C:\Program Files Extra\tool.exe" must not count as being inside "C:\Program Files".
    public static bool IsInsideFolder(string path, string folder)
    {
        string fullPath = Path.GetFullPath(path);
        string fullFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase);
    }
}
