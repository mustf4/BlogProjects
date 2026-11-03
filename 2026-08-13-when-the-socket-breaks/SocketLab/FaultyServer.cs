using System.Net;
using System.Net.Sockets;

public enum Fault { Freeze, Reset, Close }

// A loopback server for failure tests. It answers "PING n" with "PONG n", and fails on command:
// it can stop responding while keeping the connection open, reset the connection, or close it cleanly.
public sealed class FaultyServer : IAsyncDisposable
{
    private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();
    private TcpListener? _listener;
    private Socket? _current;
    private volatile bool _frozen;

    public int Port { get; private set; }

    public void Start(int port = 0)
    {
        _listener?.Stop();                                         // each test starts from a fresh server
        _current?.Close();
        _frozen = false;
        TcpListener listener = new TcpListener(IPAddress.Loopback, port);
        listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        _listener = listener;
        _ = AcceptAsync(listener);
    }

    // The server process goes away: no listener, and the open connection is closed.
    public void Stop()
    {
        _listener?.Stop();
        Inject(Fault.Close);
    }

    public void Inject(Fault fault)
    {
        Socket? socket = _current;
        switch (fault)
        {
            case Fault.Freeze:
                _frozen = true;                                    // keep the socket, stop reading and answering
                break;
            case Fault.Reset when socket is not null:
                socket.LingerState = new LingerOption(true, 0);    // closing with zero linger sends a RST
                socket.Close();
                break;
            case Fault.Close when socket is not null:
                socket.Shutdown(SocketShutdown.Both);              // an orderly FIN
                socket.Close();
                break;
        }
    }

    private async Task AcceptAsync(TcpListener listener)
    {
        try
        {
            while (true)
            {
                Socket socket = await listener.AcceptSocketAsync(_shutdown.Token);
                _current = socket;
                _ = ServeAsync(socket);
            }
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException or OperationCanceledException)
        {
            // The listener was stopped.
        }
    }

    private async Task ServeAsync(Socket socket)
    {
        try
        {
            using NetworkStream stream = new NetworkStream(socket, ownsSocket: true);
            using StreamReader reader = new StreamReader(stream);
            using StreamWriter writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\n" };
            while (await reader.ReadLineAsync(_shutdown.Token) is string line)
            {
                if (_frozen)
                    await Task.Delay(Timeout.Infinite, _shutdown.Token);   // a hung peer: connected, silent, not reading
                if (line.StartsWith("PING ", StringComparison.Ordinal))
                    await writer.WriteLineAsync("PONG " + line[5..]);
            }
        }
        catch (Exception)
        {
            // The connection ends however the test ends it.
        }
    }

    public ValueTask DisposeAsync()
    {
        _shutdown.Cancel();
        _listener?.Stop();
        _current?.Close();
        return ValueTask.CompletedTask;
    }
}
