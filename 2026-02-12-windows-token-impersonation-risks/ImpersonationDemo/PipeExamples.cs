using System.IO.Pipes;
using System.Security.Principal;

public static class ClientFileAccess
{
    // Unsafe: the service opens whatever path the client names, with the service's own rights.
    public static byte[] ReadForClientUnsafe(string path) => File.ReadAllBytes(path);

    // Safe: the file is opened as the client, so Windows checks the client's rights, links included.
    // Call it after reading the request from the pipe; Windows requires that before impersonating the client.
    public static byte[] ReadForClient(NamedPipeServerStream pipe, string path)
    {
        FileStream? opened = null;
        pipe.RunAsClient(() => opened = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));

        // The access decision was made when the file was opened. Reading the handle as the service is fine.
        using (FileStream file = opened!)
        {
            using MemoryStream copy = new MemoryStream();
            file.CopyTo(copy);
            return copy.ToArray();
        }
    }

    // When a privileged process connects to a pipe served by a less trusted one:
    // let the server identify you, never act as you.
    public static NamedPipeClientStream ConnectIdentificationOnly(string pipeName) =>
        new(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
}
