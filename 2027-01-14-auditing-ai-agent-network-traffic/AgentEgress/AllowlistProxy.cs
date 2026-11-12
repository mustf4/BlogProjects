using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace AgentEgress;

public sealed record ProxyDecision(DateTime Time, string Target, bool Allowed, string Outcome);

/// <summary>
/// A minimal HTTPS proxy: it accepts CONNECT host:443 for allowed hosts and refuses everything else. Clients
/// find it through the HTTPS_PROXY environment variable, so it only sees clients that honor that variable.
/// </summary>
public sealed class AllowlistProxy(Policy policy) : IDisposable
{
    private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new CancellationTokenSource();

    public ConcurrentQueue<ProxyDecision> Decisions { get; } = new ConcurrentQueue<ProxyDecision>();

    public IPEndPoint Start()
    {
        _listener.Start();
        _ = AcceptLoopAsync(_stop.Token);
        return (IPEndPoint)_listener.LocalEndpoint;
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client = await _listener.AcceptTcpClientAsync(ct);
            _ = HandleAsync(client, ct);
        }
    }

    private async Task HandleAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            DateTime time = DateTime.Now;
            string target = "(no request)";
            bool allowed = false;
            try
            {
                NetworkStream downstream = client.GetStream();
                string[] request = (await ReadHeaderAsync(downstream, ct)).Split("\r\n")[0].Split(' ');
                bool isConnect = request.Length >= 2 && request[0] == "CONNECT";
                target = request.Length >= 2 ? (isConnect ? request[1] : $"{request[0]} {request[1]}") : "(malformed)";
                int colon = target.LastIndexOf(':');
                string host = colon > 0 ? target[..colon] : target;
                allowed = isConnect && target.EndsWith(":443", StringComparison.Ordinal) && policy.IsAllowed(host);

                if (!allowed)
                {
                    await downstream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\n\r\n"), ct);
                    Decisions.Enqueue(new ProxyDecision(time, target, false, "answered 403"));
                    return;
                }
                using TcpClient upstream = new TcpClient();
                await upstream.ConnectAsync(host, 443, ct);
                await downstream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection Established\r\n\r\n"), ct);
                Decisions.Enqueue(new ProxyDecision(time, target, true, $"tunnel to {upstream.Client.RemoteEndPoint}"));
                NetworkStream up = upstream.GetStream();
                await Task.WhenAny(downstream.CopyToAsync(up, ct), up.CopyToAsync(downstream, ct));
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
            {
                // Record failures before the tunnel opened; after that, the client or server simply went away.
                if (!Decisions.Any(d => d.Time == time && d.Target == target))
                    Decisions.Enqueue(new ProxyDecision(time, target, allowed, $"failed: {ex.GetType().Name}: {ex.Message}"));
            }
        }
    }

    private static async Task<string> ReadHeaderAsync(NetworkStream stream, CancellationToken ct)
    {
        // The client sends the request header and waits for an answer, so reading up to the blank line is safe.
        byte[] buffer = new byte[8192];
        int length = 0;
        while (length < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(length, 1), ct);
            if (read == 0) break;
            length++;
            if (length >= 4 && buffer[length - 4] == '\r' && buffer[length - 3] == '\n' && buffer[length - 2] == '\r' && buffer[length - 1] == '\n')
                break;
        }
        return Encoding.ASCII.GetString(buffer, 0, length);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
    }
}
