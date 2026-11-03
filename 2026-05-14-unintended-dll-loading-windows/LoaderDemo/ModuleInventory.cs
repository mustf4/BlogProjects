using System.Diagnostics;
using System.Runtime.InteropServices;

// Lists every module loaded into this process and flags those that come from an unexpected folder.
// Run it after startup and after plugins load, and report the result with the rest of the agent's health data.
public static class ModuleInventory
{
    public static IReadOnlyList<(string Path, string Reason)> Unexpected()
    {
        string[] trusted =
        [
            Environment.SystemDirectory,                                                    // C:\Windows\System32
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "WinSxS"),
            AppContext.BaseDirectory,                                                       // our protected install folder
            Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", ".."),      // the .NET install root, if used
        ];

        using Process process = Process.GetCurrentProcess();
        return process.Modules.Cast<ProcessModule>()
            .Select(m => m.FileName)
            .Where(path => !trusted.Any(folder => IsInside(path, folder)))
            .Select(path => (path, Path.GetDirectoryName(path)!))
            .ToList();
    }

    private static bool IsInside(string path, string folder)
    {
        string prefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
