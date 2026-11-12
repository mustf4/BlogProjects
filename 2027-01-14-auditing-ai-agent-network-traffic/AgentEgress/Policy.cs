using System.Net;

namespace AgentEgress;

/// <summary>
/// The hosts an agent may reach, one per line; "anthropic.com" also allows its subdomains. Lines starting
/// with '#' are comments.
/// </summary>
public sealed class Policy(IReadOnlyList<string> allowedHosts, IPEndPoint proxy)
{
    public IPEndPoint Proxy { get; } = proxy;

    public static Policy Load(string path, IPEndPoint proxy) => new Policy(
        File.ReadAllLines(path).Select(l => l.Trim().ToLowerInvariant())
            .Where(l => l.Length > 0 && !l.StartsWith('#')).ToList(),
        proxy);

    public bool IsAllowed(string host)
    {
        host = host.TrimEnd('.').ToLowerInvariant();
        return allowedHosts.Any(a => host == a || host.EndsWith("." + a, StringComparison.Ordinal));
    }

    public string ClassifyConnection(IPAddress address, int port, string host)
    {
        if (address.Equals(Proxy.Address) && port == Proxy.Port) return "via proxy";
        if (IPAddress.IsLoopback(address)) return "local";
        if (port == 53) return "DIRECT DNS (bypasses the resolver)";
        if (host.Length > 0 && IsAllowed(host)) return "direct, allowed host";
        return host.Length > 0 ? "DIRECT, NOT ALLOWED" : "DIRECT, NO NAME (address used without a lookup)";
    }

    public string ClassifyQuery(string name)
    {
        if (name.Split('.').Any(LooksEncoded)) return "SUSPICIOUS: encoded-looking label";
        return IsAllowed(name) ? "allowed name" : "name not on the allowlist";
    }

    // A heuristic, not proof: exfiltration packs encoded data into labels, which makes them long or pure hex.
    // Legitimate names can trip it too (some CDN and load balancer names are long), so treat it as a lead.
    private static bool LooksEncoded(string label) =>
        label.Length >= 24 || (label.Length >= 16 && label.All(Uri.IsHexDigit));
}
