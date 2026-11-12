using System.Diagnostics;
using System.Net;
using System.Text.Json;
using AgentEgress;

// AgentEgress run <allowlist.txt> <command line>
// Starts the allowlist proxy and the ETW monitor, runs the command (an AI agent, or a script that behaves like
// one) with HTTPS_PROXY pointing at the proxy, and reports every connection and DNS query its process tree made.
// Needs an elevated prompt for the ETW kernel session.
if (args.Length < 3 || args[0] != "run")
{
    Console.WriteLine("AgentEgress run <allowlist.txt> <command line>");
    return 1;
}

using AllowlistProxy proxy = new AllowlistProxy(Policy.Load(args[1], new IPEndPoint(IPAddress.Loopback, 0)));
IPEndPoint proxyEndPoint = proxy.Start();
Policy policy = Policy.Load(args[1], proxyEndPoint);

using EgressMonitor monitor = new EgressMonitor(policy);
monitor.Start();
await Task.Delay(TimeSpan.FromSeconds(2)); // let both ETW sessions start delivering before the agent runs

string commandLine = string.Join(' ', args.Skip(2));
ProcessStartInfo start = new ProcessStartInfo("cmd.exe", $"/c {commandLine}") { UseShellExecute = false };
string proxyUrl = $"http://{proxyEndPoint}";
start.Environment["HTTPS_PROXY"] = proxyUrl;
start.Environment["HTTP_PROXY"] = proxyUrl;
start.Environment["NO_PROXY"] = "";

Stopwatch elapsed = Stopwatch.StartNew();
using (Process agent = Process.Start(start))
{
    monitor.Watch(agent.Id, "cmd.exe");
    await agent.WaitForExitAsync();
}
Console.WriteLine();
Console.WriteLine($"Agent finished after {elapsed.Elapsed.TotalSeconds:F1} s; waiting for late ETW events.");
await Task.Delay(TimeSpan.FromSeconds(5)); // ETW delivers in buffers; DNS completion events can lag

List<EgressEvent> events = monitor.Report();
Console.WriteLine();
Console.WriteLine("What the process tree did (ETW):");
foreach (EgressEvent e in events)
    Console.WriteLine($"  {e.Time:HH:mm:ss.fff} {e.ProcessId,6} {e.Image,-16} {e.Kind,-7} {Trim(e.Target, 60),-60} {Trim(e.Host, 30),-30} {e.Verdict}");

Console.WriteLine();
Console.WriteLine("What the proxy decided:");
foreach (ProxyDecision d in proxy.Decisions.OrderBy(d => d.Time))
    Console.WriteLine($"  {d.Time:HH:mm:ss.fff} {(d.Allowed ? "ALLOWED" : "DENIED "),-8} {d.Target,-28} {d.Outcome}");

List<EgressEvent> network = events.Where(e => e.Kind is "tcp" or "udp").ToList();
Console.WriteLine();
Console.WriteLine($"Summary: {events.Count(e => e.Kind == "process")} child processes, {network.Count} connections " +
    $"({network.Count(e => e.Verdict == "via proxy")} via the proxy, {network.Count(e => e.Verdict.StartsWith("DIRECT"))} around it), " +
    $"{events.Count(e => e.Kind == "dns")} DNS queries ({events.Count(e => e.Verdict.StartsWith("SUSPICIOUS"))} suspicious), " +
    $"proxy: {proxy.Decisions.Count(d => d.Allowed)} allowed, {proxy.Decisions.Count(d => !d.Allowed)} denied");

string log = Path.Combine(Environment.CurrentDirectory, "egress-events.jsonl");
File.WriteAllLines(log, events.Select(e => JsonSerializer.Serialize(e)));
Console.WriteLine($"Events written to {log}");
return 0;

static string Trim(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
