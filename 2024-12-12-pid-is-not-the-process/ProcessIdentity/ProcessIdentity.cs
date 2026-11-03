using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

internal static class Native
{
    public const uint PROCESS_TERMINATE = 0x0001;
    public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    public const uint SYNCHRONIZE = 0x00100000;

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern SafeProcessHandle OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool GetProcessTimes(SafeProcessHandle process, out long creation, out long exit, out long kernel, out long user);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool QueryFullProcessImageName(SafeProcessHandle process, uint flags, char[] buffer, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool TerminateProcess(SafeProcessHandle process, uint exitCode);
}

// A process pinned by an open handle. While this object is alive, Windows cannot give its ID to another process.
public sealed class ProcessIdentity : IDisposable
{
    private ProcessIdentity(SafeProcessHandle handle, int processId, DateTime startTimeUtc, string imagePath)
    {
        Handle = handle;
        ProcessId = processId;
        StartTimeUtc = startTimeUtc;
        ImagePath = imagePath;
    }

    public SafeProcessHandle Handle { get; }
    public int ProcessId { get; }
    public DateTime StartTimeUtc { get; }
    public string ImagePath { get; }

    // expectedStartTimeUtc comes from the event that mentioned the process, for example a driver notification.
    public static ProcessIdentity? TryOpen(int processId, DateTime? expectedStartTimeUtc = null, uint extraAccess = 0)
    {
        SafeProcessHandle handle = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION | Native.SYNCHRONIZE | extraAccess, false, processId);
        if (handle.IsInvalid)
            return null;

        if (!Native.GetProcessTimes(handle, out long creation, out _, out _, out _)
            || (expectedStartTimeUtc is { } expected && DateTime.FromFileTimeUtc(creation) != expected))
        {
            // Either the process cannot be read, or its ID now belongs to a different process.
            handle.Dispose();
            return null;
        }

        char[] buffer = new char[32_768];
        int size = buffer.Length;
        string path = Native.QueryFullProcessImageName(handle, 0, buffer, ref size) ? new string(buffer, 0, size) : "";
        return new ProcessIdentity(handle, processId, DateTime.FromFileTimeUtc(creation), path);
    }

    // Terminates exactly this process. Requires PROCESS_TERMINATE in extraAccess.
    public bool Terminate(uint exitCode) => Native.TerminateProcess(Handle, exitCode);

    public void Dispose() => Handle.Dispose();
}
