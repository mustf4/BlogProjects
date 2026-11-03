using System.Diagnostics;
using System.Net.Sockets;

public sealed record ConnectionOptions(
    TimeSpan ConnectTimeout,
    TimeSpan HeartbeatInterval,
    TimeSpan HeartbeatTimeout,
    TimeSpan InitialBackoff,
    TimeSpan MaxBackoff);

// Keeps one TCP connection usable for a long-running service: connect with a deadline, prove that the
// connection still delivers data with application-level heartbeats, and reconnect with capped, jittered backoff.
public sealed class ResilientConnection(string host, int port, ConnectionOptions options, Action<string> log)
{
    public async Task RunAsync(CancellationToken ct)
    {
        int failures = 0;
        while (!ct.IsCancellationRequested)
        {
            long connectedAt = 0;
            try
            {
                using TcpClient client = await ConnectAsync(ct);
                log("connected");
                connectedAt = Stopwatch.GetTimestamp();
                await RunSessionAsync(client, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                log($"connection lost: {Describe(ex)}");
            }

            // Only a session that stayed up resets the backoff. A server that accepts and immediately
            // drops connections must not turn this loop into a reconnect storm.
            if (connectedAt != 0 && Stopwatch.GetElapsedTime(connectedAt) > options.HeartbeatTimeout)
                failures = 0;
            TimeSpan delay = Backoff(failures++);
            log($"retrying in {delay.TotalMilliseconds:F0} ms");
            await Task.Delay(delay, ct);
        }
    }

    private async Task<TcpClient> ConnectAsync(CancellationToken ct)
    {
        TcpClient client = new TcpClient();
        try
        {
            // The operating system's own connect timeout is far longer than most services can wait.
            using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(options.ConnectTimeout);
            await client.ConnectAsync(host, port, deadline.Token);

            // Keep-alive detects a peer that disappeared from the network. It cannot detect a peer that hangs.
            Socket socket = client.Client;
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
            socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 30);
            socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 5);
            socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, 3);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private async Task RunSessionAsync(TcpClient client, CancellationToken ct)
    {
        using CancellationTokenSource session = CancellationTokenSource.CreateLinkedTokenSource(ct);
        NetworkStream stream = client.GetStream();
        StreamReader reader = new StreamReader(stream);
        StreamWriter writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\n" };
        long lastReceived = Stopwatch.GetTimestamp();

        Task receiving = Task.Run(async () =>
        {
            while (await reader.ReadLineAsync(session.Token) is not null)
                Interlocked.Exchange(ref lastReceived, Stopwatch.GetTimestamp());   // any data proves the path works
            throw new IOException("The server closed the connection.");
        });

        Task heartbeat = Task.Run(async () =>
        {
            long sequence = 0;
            using PeriodicTimer timer = new PeriodicTimer(options.HeartbeatInterval);
            while (await timer.WaitForNextTickAsync(session.Token))
            {
                if (Stopwatch.GetElapsedTime(Interlocked.Read(ref lastReceived)) > options.HeartbeatTimeout)
                    throw new TimeoutException($"no data for {options.HeartbeatTimeout.TotalSeconds:F0} s");

                // A write can block forever too, once the peer stops reading and the buffers are full.
                using CancellationTokenSource writeDeadline = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
                writeDeadline.CancelAfter(options.HeartbeatTimeout);
                await writer.WriteLineAsync($"PING {++sequence}".AsMemory(), writeDeadline.Token);
            }
        });

        Task first = await Task.WhenAny(receiving, heartbeat);
        session.Cancel();                                       // stop the other loop
        try
        {
            await Task.WhenAll(receiving, heartbeat);
        }
        catch
        {
            // Observed below through the task that finished first.
        }
        await first;                                            // rethrow the reason the session ended
    }

    // Full jitter: a random delay up to an exponentially growing cap, so that clients do not retry in step.
    private TimeSpan Backoff(int failures)
    {
        double cap = Math.Min(options.MaxBackoff.TotalMilliseconds, options.InitialBackoff.TotalMilliseconds * Math.Pow(2, failures));
        return TimeSpan.FromMilliseconds(Random.Shared.NextDouble() * cap);
    }

    private static string Describe(Exception ex) => ex switch
    {
        SocketException s => $"socket error {s.SocketErrorCode}",
        IOException { InnerException: SocketException s } => $"socket error {s.SocketErrorCode}",
        OperationCanceledException => "timed out",
        _ => ex.Message,
    };
}
