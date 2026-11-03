using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// Usage: EvidenceCollector <dump> <log file> <output .md> [path to dotnet-dump]
// Turns a crash into a numbered evidence file. Every statement about the crash must cite an item from it.
string dump = Path.GetFullPath(args[0]);
string logFile = args[1];
string output = args[2];
string dotnetDump = args.Length > 3 ? args[3] : "dotnet-dump";
DateTime crashedAt = File.GetLastWriteTimeUtc(dump);
string application = Path.GetFileName(dump).Split('-')[0];   // the name pattern %e-%p-%t starts with the executable

StringBuilder md = new StringBuilder();
int id = 0;
md.AppendLine($"# Crash evidence: {Path.GetFileName(dump)}");
md.AppendLine();
md.AppendLine($"- Dump written {crashedAt:u}, {new FileInfo(dump).Length / 1048576} MB, SHA-256 {Sha256(dump)[..16]}");
md.AppendLine($"- Collected by EvidenceCollector on {Environment.MachineName}; the dump itself stays on this machine.");

// Fixed commands, always the same order, so evidence files from different crashes can be compared.
Add("`eeversion`", Analyze("eeversion"));
string threads = Analyze("clrthreads");
Add("`clrthreads`", threads);

// The dump's current thread is not necessarily the one that failed. Select the thread with an exception first.
Match? faulting = threads.Split('\n')
    .Select(line => Regex.Match(line, @"^\s*(\d+)\s+\d+\s+[0-9a-f]+\s.*\s([\w.]+Exception)\s"))
    .FirstOrDefault(m => m.Success);
if (faulting is not null)
{
    string thread = faulting.Groups[1].Value;
    Add($"`pe -nested` on thread {thread}, the thread with {faulting.Groups[2].Value}", Analyze($"setthread {thread}", "pe -nested"));
    Add($"`clrstack` on thread {thread}", Analyze($"setthread {thread}", "clrstack"));
}
else
{
    Add("No thread with a managed exception", "Collect `clrstack -all` and inspect the threads by hand.");
}
Add("`dumpheap -stat -min 1000`", Analyze("dumpheap -stat -min 1000"));

string[] logLines = File.Exists(logFile)
    ? File.ReadLines(logFile).TakeLast(20).ToArray()
    : ["(no log file)"];
Add($"Last {logLines.Length} lines of {Path.GetFileName(logFile)}", string.Join('\n', logLines));

Add($".NET Runtime events (ID 1026) for {application} within 10 minutes of the dump", RuntimeEvents(crashedAt, application));
File.WriteAllText(output, md.ToString().ReplaceLineEndings("\n"));
Console.WriteLine($"{id} evidence items written to {output}");

void Add(string title, string text)
{
    md.AppendLine();
    md.AppendLine($"## E{++id}: {title}");
    md.AppendLine();
    md.AppendLine("```");
    md.AppendLine(text.Trim());
    md.AppendLine("```");
}

string Analyze(params string[] commands)
{
    ProcessStartInfo start = new ProcessStartInfo(dotnetDump) { RedirectStandardOutput = true, RedirectStandardError = true };
    start.ArgumentList.Add("analyze");
    start.ArgumentList.Add(dump);
    foreach (string command in commands.Append("exit"))
    {
        start.ArgumentList.Add("--command");
        start.ArgumentList.Add(command);
    }
    using Process process = Process.Start(start)!;
    Task<string> stdout = process.StandardOutput.ReadToEndAsync();
    Task<string> stderr = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    string text = stdout.Result + stderr.Result;
    IEnumerable<string> lines = text.Split('\n').Select(l => l.TrimEnd()).Where(l => !l.StartsWith("Loading core dump") && !l.StartsWith("Ready to process"));
    return string.Join('\n', lines.Take(80));   // enough to reason about, small enough to read
}

static string RuntimeEvents(DateTime around, string application)
{
    EventLogQuery query = new EventLogQuery("Application", PathType.LogName,
        "*[System[Provider[@Name='.NET Runtime'] and EventID=1026]]") { ReverseDirection = true };
    using EventLogReader reader = new EventLogReader(query);
    List<string> found = new List<string>();
    for (EventRecord? e = reader.ReadEvent(); e is not null && found.Count < 3; e = reader.ReadEvent())
    {
        using (e)
        {
            // Other programs crash too: keep only events for the process that wrote the dump.
            string? description = e.FormatDescription();
            if (e.TimeCreated is { } t && Math.Abs((t.ToUniversalTime() - around).TotalMinutes) <= 10
                && description is not null && description.StartsWith($"Application: {application}", StringComparison.OrdinalIgnoreCase))
                found.Add($"{t.ToUniversalTime():u}\n{description}");
        }
    }
    return found.Count > 0 ? string.Join("\n\n", found) : "(none)";
}

static string Sha256(string path)
{
    using FileStream stream = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(stream));
}
