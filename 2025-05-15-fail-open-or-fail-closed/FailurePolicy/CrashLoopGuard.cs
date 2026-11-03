using System.Globalization;

public sealed class CrashLoopGuard(string stateFile, TimeProvider time)
{
    private const int MaxStarts = 5;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    // Records this start. Returns true when the service has started too often recently and should start in safe mode.
    public bool RecordStart()
    {
        DateTimeOffset now = time.GetUtcNow();
        List<DateTimeOffset> recent = ReadStarts().Where(start => now - start < Window).Append(now).ToList();
        File.WriteAllLines(stateFile, recent.Select(start => start.ToString("O", CultureInfo.InvariantCulture)));
        return recent.Count > MaxStarts;
    }

    private List<DateTimeOffset> ReadStarts()
    {
        try
        {
            return File.ReadAllLines(stateFile)
                .Select(line => DateTimeOffset.Parse(line, CultureInfo.InvariantCulture))
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or FormatException)
        {
            return [];
        }
    }
}
