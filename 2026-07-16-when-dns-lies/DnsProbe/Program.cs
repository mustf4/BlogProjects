using System.Net;

using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
CancellationToken ct = timeout.Token;

if (args is ["chain", string name, string server])
{
    // The full answer from one server: CNAME chain, addresses, TTLs, and flags.
    DnsAnswer answer = await DnsWire.QueryAsync(IPAddress.Parse(server), name, DnsWire.A, ct);
    Console.WriteLine($"rcode={answer.ResponseCode} authoritative={answer.Authoritative} authenticated={answer.AuthenticData}");
    foreach (DnsRecord record in answer.Records)
        Console.WriteLine($"  {record.Name,-45} {(record.Type == DnsWire.CNAME ? "CNAME" : "A"),-5} TTL {record.Ttl,6}  {record.Data}");
    return;
}

if (args is ["redirect", string url])
{
    // HTTP redirection happens after name resolution, at the application protocol level.
    using HttpClient http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
    using HttpResponseMessage response = await http.GetAsync(url, ct);
    Console.WriteLine($"{(int)response.StatusCode} {response.StatusCode} -> {response.Headers.Location}");
    return;
}

foreach (string host in args)
{
    ResolutionReport report = await ResolutionCheck.RunAsync(host, ct);
    Console.WriteLine(report.Name);
    foreach (SourceAnswer answer in report.Answers)
        Console.WriteLine($"  {answer.Source,-24} {string.Join(", ", answer.Addresses)}");
    Console.WriteLine($"  verdict: {report.Verdict}");
}
