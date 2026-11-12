using System.Collections.Concurrent;
using System.Net;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Parsers.Kernel;
using Microsoft.Diagnostics.Tracing.Session;

namespace AgentEgress;

public sealed record EgressEvent(DateTime Time, int ProcessId, string Image, string Kind, string Target, string Host, string Verdict);

/// <summary>
/// Watches one process tree through ETW: process starts (to follow the tree), TCP connects and UDP sends from
/// the kernel, and DNS queries from Microsoft-Windows-DNS-Client. It observes; it cannot block anything.
/// Requires an elevated process.
/// </summary>
public sealed class EgressMonitor(Policy policy) : IDisposable
{
    private const int DnsQueryCompleted = 3008;

    private sealed record RawEvent(DateTime Time, int ProcessId, string Kind, IPAddress Address, int Port, string Name, List<string> Answers);

    private readonly TraceEventSession _kernel = new TraceEventSession("AgentEgress-Kernel");
    private readonly TraceEventSession _dns = new TraceEventSession("AgentEgress-Dns");
    private readonly ConcurrentDictionary<int, string> _tree = new ConcurrentDictionary<int, string>();
    private readonly ConcurrentDictionary<string, byte> _udpFlows = new ConcurrentDictionary<string, byte>();
    private readonly ConcurrentQueue<RawEvent> _raw = new ConcurrentQueue<RawEvent>();

    public void Start()
    {
        _kernel.EnableKernelProvider(KernelTraceEventParser.Keywords.Process | KernelTraceEventParser.Keywords.NetworkTCPIP);
        _kernel.Source.Kernel.ProcessStart += OnProcessStart;
        _kernel.Source.Kernel.TcpIpConnect += d => OnConnect(d.TimeStamp, d.ProcessID, d.daddr, d.dport, "tcp");
        _kernel.Source.Kernel.TcpIpConnectIPV6 += d => OnConnect(d.TimeStamp, d.ProcessID, d.daddr, d.dport, "tcp");
        _kernel.Source.Kernel.UdpIpSend += d => OnUdpSend(d.TimeStamp, d.ProcessID, d.daddr, d.dport);
        _kernel.Source.Kernel.UdpIpSendIPV6 += d => OnUdpSend(d.TimeStamp, d.ProcessID, d.daddr, d.dport);

        _dns.EnableProvider("Microsoft-Windows-DNS-Client");
        _dns.Source.Dynamic.All += OnDnsEvent;

        new Thread(() => _kernel.Source.Process()) { IsBackground = true }.Start();
        new Thread(() => _dns.Source.Process()) { IsBackground = true }.Start();
    }

    /// <summary>Starts following a process; its descendants are added as their start events arrive.</summary>
    public void Watch(int processId, string image) => _tree[processId] = image;

    private void OnProcessStart(ProcessTraceData d)
    {
        if (!_tree.ContainsKey(d.ParentID)) return;
        _tree[d.ProcessID] = d.ImageFileName;
        _raw.Enqueue(new RawEvent(d.TimeStamp, d.ProcessID, "process", null, d.ParentID, d.CommandLine, null));
    }

    private void OnConnect(DateTime time, int processId, IPAddress address, int port, string kind)
    {
        if (_tree.ContainsKey(processId)) _raw.Enqueue(new RawEvent(time, processId, kind, address, port, null, null));
    }

    private void OnUdpSend(DateTime time, int processId, IPAddress address, int port)
    {
        // UDP has no connect; record the first datagram of each flow.
        if (_tree.ContainsKey(processId) && _udpFlows.TryAdd($"{processId}|{address}|{port}", 0))
            OnConnect(time, processId, address, port, "udp");
    }

    private void OnDnsEvent(TraceEvent e)
    {
        if ((int)e.ID != DnsQueryCompleted || !_tree.ContainsKey(e.ProcessID)) return;
        // QueryResults lists answers separated by ';', IPv4 as "::ffff:a.b.c.d" and CNAMEs as "type: 5 name".
        List<string> answers = new List<string>();
        foreach (string item in ((string)e.PayloadByName("QueryResults") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string candidate = item.StartsWith("::ffff:", StringComparison.Ordinal) ? item[7..] : item;
            if (IPAddress.TryParse(candidate, out IPAddress address)) answers.Add(address.ToString());
        }
        _raw.Enqueue(new RawEvent(e.TimeStamp, e.ProcessID, "dns", null, 0, (string)e.PayloadByName("QueryName") ?? "", answers));
    }

    /// <summary>
    /// The events in time order, classified. Names are matched to addresses only now: the kernel and DNS sessions
    /// deliver in separate batches, so a connection can arrive before the lookup that preceded it.
    /// </summary>
    public List<EgressEvent> Report()
    {
        List<RawEvent> raw = _raw.OrderBy(e => e.Time).ToList();
        Dictionary<string, string> hostByAddress = new Dictionary<string, string>();
        foreach (RawEvent e in raw.Where(e => e.Kind == "dns"))
            foreach (string address in e.Answers) hostByAddress[address] = e.Name;

        return raw.Select(e =>
        {
            string image = _tree.GetValueOrDefault(e.ProcessId, "?");
            if (e.Kind == "process") return new EgressEvent(e.Time, e.ProcessId, image, e.Kind, e.Name, "", $"child of {e.Port}");
            if (e.Kind == "dns")
                return new EgressEvent(e.Time, e.ProcessId, image, e.Kind, e.Name,
                    e.Answers.Count == 0 ? "no address" : string.Join(", ", e.Answers), policy.ClassifyQuery(e.Name));
            string host = hostByAddress.GetValueOrDefault(e.Address.ToString(), "");
            return new EgressEvent(e.Time, e.ProcessId, image, e.Kind, $"{e.Address}:{e.Port}", host,
                policy.ClassifyConnection(e.Address, e.Port, host));
        }).ToList();
    }

    public void Dispose()
    {
        _kernel.Dispose();
        _dns.Dispose();
    }
}
