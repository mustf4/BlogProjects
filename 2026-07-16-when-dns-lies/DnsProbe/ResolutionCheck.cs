using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;

public sealed record SourceAnswer(string Source, IReadOnlyList<string> Addresses);

public sealed record ResolutionReport(string Name, IReadOnlyList<SourceAnswer> Answers, string Verdict);

// Asks the same question three ways and compares the answers:
// what applications get, what the configured DNS servers say, and what an independent resolver says over HTTPS.
public static class ResolutionCheck
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
    private static readonly string[] SinkholeAddresses = ["0.0.0.0", "127.0.0.1", "::", "::1"];

    public static async Task<ResolutionReport> RunAsync(string name, CancellationToken ct)
    {
        List<SourceAnswer> answers = new List<SourceAnswer>();

        // What every application on this machine gets: the DNS Client service, its cache, and the hosts file.
        IPAddress[] system = await Dns.GetHostAddressesAsync(name, AddressFamily.InterNetwork, ct);
        answers.Add(new SourceAnswer("System resolver", system.Select(a => a.ToString()).Order().ToList()));

        // Each DNS server configured on an active adapter, asked directly: no cache, no hosts file.
        int number = 1;
        foreach (IPAddress server in ConfiguredServers())
        {
            DnsAnswer direct = await DnsWire.QueryAsync(server, name, DnsWire.A, ct);
            answers.Add(new SourceAnswer($"Configured server {number++}", AddressesOf(direct)));
        }

        // An independent resolver over HTTPS: devices on the local network cannot read or rewrite it.
        answers.Add(new SourceAnswer("Cloudflare over HTTPS", await QueryOverHttpsAsync(name, ct)));

        return new ResolutionReport(name, answers, Judge(name, answers));
    }

    private static string Judge(string name, IReadOnlyList<SourceAnswer> answers)
    {
        IReadOnlyList<string> system = answers[0].Addresses;
        IReadOnlyList<string> independent = answers[^1].Addresses;
        IEnumerable<SourceAnswer> configured = answers.Skip(1).SkipLast(1);

        if (HostsFile.Lookup(name) is { } mapped)
            return $"overridden by the hosts file ({mapped})";
        if (system.Any(a => SinkholeAddresses.Contains(a)))
            return "sinkholed: the answer points nowhere on purpose";
        // The machine and its own DNS server should agree; if they do not, something local changes answers.
        if (configured.Any(c => !c.Addresses.Intersect(system).Any()))
            return "the system resolver differs from its own DNS server: look for local interception or a stale cache";
        // Different resolvers legitimately get different CDN edges, so this is a lead, not a verdict.
        if (!system.Intersect(independent).Any())
            return "differs from the independent resolver: normal for CDNs, suspicious for names you host yourself";
        return "consistent";
    }

    private static IReadOnlyList<string> AddressesOf(DnsAnswer answer) =>
        answer.Records.Where(r => r.Type == DnsWire.A).Select(r => r.Data).Order().ToList();

    private static async Task<IReadOnlyList<string>> QueryOverHttpsAsync(string name, CancellationToken ct)
    {
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get,
            $"https://cloudflare-dns.com/dns-query?name={Uri.EscapeDataString(name)}&type=A");
        request.Headers.Accept.ParseAdd("application/dns-json");
        using HttpResponseMessage response = await Http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.TryGetProperty("Answer", out JsonElement records)
            ? records.EnumerateArray().Where(r => r.GetProperty("type").GetInt32() == DnsWire.A)
                .Select(r => r.GetProperty("data").GetString()!).Order().ToList()
            : [];
    }

    private static IEnumerable<IPAddress> ConfiguredServers() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().DnsAddresses)
            .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
            .Distinct();
}

public static class HostsFile
{
    // Returns the address the hosts file assigns to a name, if any. The DNS Client consults it before any server.
    public static string? Lookup(string name)
    {
        string path = Path.Combine(Environment.SystemDirectory, "drivers", "etc", "hosts");
        foreach (string line in File.ReadLines(path))
        {
            string[] fields = line.Split('#')[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length >= 2 && fields.Skip(1).Contains(name, StringComparer.OrdinalIgnoreCase))
                return fields[0];
        }
        return null;
    }
}
