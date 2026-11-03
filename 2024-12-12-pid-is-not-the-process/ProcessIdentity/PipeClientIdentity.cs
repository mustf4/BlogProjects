using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

public static class PipeClientIdentity
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out int clientProcessId);

    // connectedAtUtc is recorded right after WaitForConnectionAsync completes.
    public static ProcessIdentity? Identify(NamedPipeServerStream pipe, DateTime connectedAtUtc)
    {
        if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle, out int clientId))
            return null;

        ProcessIdentity? client = ProcessIdentity.TryOpen(clientId);
        // A process created after the connection cannot be the client; its ID was reused.
        if (client is not null && client.StartTimeUtc > connectedAtUtc)
        {
            client.Dispose();
            return null;
        }
        return client;
    }
}
