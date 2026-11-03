using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

// Failure experiments against a loopback server. Each prints what the client noticed, and how fast.
await using FaultyServer server = new FaultyServer();
server.Start();

Console.WriteLine($"1. Peer hangs, pending read:              {await ObserveAsync(server, Fault.Freeze, keepAlive: false)}");
Console.WriteLine($"2. Peer hangs, pending read + keep-alive: {await ObserveAsync(server, Fault.Freeze, keepAlive: true)}");
Console.WriteLine($"3. Peer hangs, writing into it:           {await WriteIntoHungPeerAsync(server)}");
Console.WriteLine($"4. Peer hangs, application heartbeat:     {await HeartbeatDetectsAsync(server)}");
Console.WriteLine($"5. Peer resets the connection:            {await ObserveAsync(server, Fault.Reset, keepAlive: false)}");
Console.WriteLine($"6. Peer closes the connection cleanly:    {await ObserveAsync(server, Fault.Close, keepAlive: false)}");
Console.WriteLine($"7. Server down for 5 s, then back:        {await RestartAsync(server)}");
Console.WriteLine($"8. Connect to an unreachable address:     {await ConnectUnreachableAsync(limit: null)}");
Console.WriteLine($"9. Same, with a 3 s connect deadline:     {await ConnectUnreachableAsync(limit: TimeSpan.FromSeconds(3))}");
Console.WriteLine($"10. 2,000 short connections:              {await TimeWaitAsync(server, 2_000)}");

static async Task<string> ObserveAsync(FaultyServer server, Fault fault, bool keepAlive)
{
    server.Start(server.Port);
    using TcpClient client = new TcpClient();
    await client.ConnectAsync(IPAddress.Loopback, server.Port);
    if (keepAlive)
    {
        // Aggressive on purpose: first probe after 1 s idle, then every second, give up after 3 lost probes.
        client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 1);
        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 1);
        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, 3);
    }
    NetworkStream stream = client.GetStream();
    byte[] buffer = new byte[256];
    await stream.WriteAsync("PING 1\n"u8.ToArray());
    await stream.ReadAsync(buffer);                                        // PONG 1: the connection works

    long injected;
    Task<int> read;
    if (fault == Fault.Freeze)
    {
        server.Inject(Fault.Freeze);
        await stream.WriteAsync("PING 2\n"u8.ToArray());                   // read by the server, never answered
        injected = Stopwatch.GetTimestamp();
        read = stream.ReadAsync(buffer).AsTask();
    }
    else
    {
        read = stream.ReadAsync(buffer).AsTask();                          // waiting for data when the fault happens
        await Task.Delay(200);
        injected = Stopwatch.GetTimestamp();
        server.Inject(fault);
    }

    if (await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(15))) != read)
        return "nothing after 15 s; the read is still waiting";
    double ms = Stopwatch.GetElapsedTime(injected).TotalMilliseconds;
    try
    {
        int received = await read;
        return received == 0 ? $"read returned 0 (end of stream) after {ms:F1} ms" : $"received {received} bytes";
    }
    catch (IOException ex) when (ex.InnerException is SocketException socketError)
    {
        return $"{socketError.SocketErrorCode} after {ms:F1} ms";
    }
}

static async Task<string> WriteIntoHungPeerAsync(FaultyServer server)
{
    server.Start(server.Port);
    using TcpClient client = new TcpClient();
    await client.ConnectAsync(IPAddress.Loopback, server.Port);
    NetworkStream stream = client.GetStream();
    server.Inject(Fault.Freeze);
    await stream.WriteAsync("PING 1\n"u8.ToArray());

    byte[] chunk = new byte[64 * 1024];
    long accepted = 0;
    while (accepted < 1L << 30)
    {
        using CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            await stream.WriteAsync(chunk, deadline.Token);
            accepted += chunk.Length;
        }
        catch (OperationCanceledException)
        {
            return $"{accepted / 1024:N0} KB of writes succeeded, then a write blocked";
        }
    }
    return "over 1 GB accepted";
}

static async Task<string> HeartbeatDetectsAsync(FaultyServer server)
{
    server.Start(server.Port);
    List<(long At, string Message)> events = new List<(long At, string Message)>();
    ConnectionOptions options = new ConnectionOptions(
        ConnectTimeout: TimeSpan.FromSeconds(3), HeartbeatInterval: TimeSpan.FromSeconds(1), HeartbeatTimeout: TimeSpan.FromSeconds(3),
        InitialBackoff: TimeSpan.FromMilliseconds(100), MaxBackoff: TimeSpan.FromSeconds(2));
    ResilientConnection connection = new ResilientConnection("127.0.0.1", server.Port, options, m => { lock (events) events.Add((Stopwatch.GetTimestamp(), m)); });
    using CancellationTokenSource stop = new CancellationTokenSource();
    Task running = connection.RunAsync(stop.Token);

    await WaitForAsync(events, "connected", 0);
    await Task.Delay(1500);                                                // a couple of healthy heartbeats
    long injected = Stopwatch.GetTimestamp();
    server.Inject(Fault.Freeze);
    (long At, string Message) lost = await WaitForAsync(events, "connection lost", injected);
    stop.Cancel();
    await running.ContinueWith(_ => { });
    return $"{lost.Message} after {Stopwatch.GetElapsedTime(injected, lost.At).TotalSeconds:F1} s";
}

static async Task<string> RestartAsync(FaultyServer server)
{
    server.Start(server.Port);
    int port = server.Port;
    List<(long At, string Message)> events = new List<(long At, string Message)>();
    ConnectionOptions options = new ConnectionOptions(
        ConnectTimeout: TimeSpan.FromSeconds(3), HeartbeatInterval: TimeSpan.FromSeconds(1), HeartbeatTimeout: TimeSpan.FromSeconds(3),
        InitialBackoff: TimeSpan.FromMilliseconds(100), MaxBackoff: TimeSpan.FromSeconds(2));
    ResilientConnection connection = new ResilientConnection("127.0.0.1", port, options, m => { lock (events) events.Add((Stopwatch.GetTimestamp(), m)); });
    using CancellationTokenSource stop = new CancellationTokenSource();
    Task running = connection.RunAsync(stop.Token);

    await WaitForAsync(events, "connected", 0);
    long down = Stopwatch.GetTimestamp();
    server.Stop();
    (long At, string Message) lost = await WaitForAsync(events, "connection lost", down);
    await Task.Delay(TimeSpan.FromSeconds(5));
    long up = Stopwatch.GetTimestamp();
    server.Start(port);
    (long At, string Message) back = await WaitForAsync(events, "connected", up);
    stop.Cancel();
    await running.ContinueWith(_ => { });

    int attempts;
    lock (events)
        attempts = events.Count(e => e.At > down && e.At < back.At && e.Message.StartsWith("connection lost", StringComparison.Ordinal));
    return $"lost after {Stopwatch.GetElapsedTime(down, lost.At).TotalMilliseconds:F0} ms ({lost.Message[17..]}), " +
        $"{attempts} failed attempts, reconnected {Stopwatch.GetElapsedTime(up, back.At).TotalMilliseconds:F0} ms after the server returned";
}

static async Task<string> ConnectUnreachableAsync(TimeSpan? limit)
{
    // 192.0.2.0/24 is reserved for documentation: nothing answers there.
    using TcpClient client = new TcpClient();
    using CancellationTokenSource deadline = limit is TimeSpan l ? new CancellationTokenSource(l) : new CancellationTokenSource();
    long started = Stopwatch.GetTimestamp();
    try
    {
        await client.ConnectAsync(IPAddress.Parse("192.0.2.1"), 443, deadline.Token);
        return "connected";
    }
    catch (SocketException ex)
    {
        return $"{ex.SocketErrorCode} after {Stopwatch.GetElapsedTime(started).TotalSeconds:F1} s";
    }
    catch (OperationCanceledException)
    {
        return $"our deadline ended it after {Stopwatch.GetElapsedTime(started).TotalSeconds:F1} s";
    }
}

static async Task<string> TimeWaitAsync(FaultyServer server, int count)
{
    server.Start(server.Port);
    for (int i = 0; i < count; i++)
    {
        using TcpClient client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, server.Port);
    }   // the client closes first, so its end of every connection waits in TIME_WAIT
    await Task.Delay(500);
    int waiting = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections()
        .Count(c => c.State == TcpState.TimeWait && c.RemoteEndPoint.Port == server.Port);
    return $"{waiting:N0} client sockets in TIME_WAIT afterwards";
}

static async Task<(long At, string Message)> WaitForAsync(List<(long At, string Message)> events, string prefix, long after)
{
    for (int i = 0; i < 3000; i++)
    {
        lock (events)
            foreach ((long At, string Message) e in events)
                if (e.At > after && e.Message.StartsWith(prefix, StringComparison.Ordinal))
                    return e;
        await Task.Delay(10);
    }
    throw new TimeoutException($"No '{prefix}' event within 30 s.");
}
