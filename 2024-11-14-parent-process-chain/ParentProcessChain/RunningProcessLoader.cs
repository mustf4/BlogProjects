using System.Management;   // NuGet package System.Management; Windows only

public static class RunningProcessLoader
{
    // Call after the live event feed is connected, so nothing starts unseen in between.
    public static void Load(ProcessTable table, Func<string, string?> getPublisher)
    {
        using ManagementObjectSearcher searcher = new ManagementObjectSearcher(
            "SELECT ProcessId, ParentProcessId, CreationDate, ExecutablePath, Name FROM Win32_Process");
        using ManagementObjectCollection results = searcher.Get();

        List<(int Id, int ParentId, DateTimeOffset Start, string Path)> processes = results.Cast<ManagementObject>()
            .Where(p => p["CreationDate"] is string)
            .Select(p => (
                Id: (int)(uint)p["ProcessId"],
                ParentId: (int)(uint)p["ParentProcessId"],
                Start: new DateTimeOffset(ManagementDateTimeConverter.ToDateTime((string)p["CreationDate"])),
                Path: p["ExecutablePath"] as string ?? (string)p["Name"]))
            .OrderBy(p => p.Start)   // parents before their children
            .ToList();

        foreach ((int Id, int ParentId, DateTimeOffset Start, string Path) p in processes)
            table.AddExisting(new ProcessInfo(new(p.Id, p.Start), p.Path, getPublisher(p.Path)), p.ParentId);
    }
}
