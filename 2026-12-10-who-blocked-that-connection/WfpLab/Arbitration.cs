using System.Buffers.Binary;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace WfpLab;

/// <summary>
/// Measures filter arbitration. Each scenario opens a dynamic session, adds two sublayers and a few filters,
/// tries one TCP connection, and closes the session, which deletes everything it added. Every filter matches
/// only this process's own connection to the target, so nothing else on the machine is affected.
/// </summary>
public static class Arbitration
{
    private const ushort HighSubLayerWeight = 0xC000;
    private const ushort LowSubLayerWeight = 0x4000;

    private sealed record Rule(string SubLayer, ulong Weight, uint Action, bool Hard)
    {
        public string Describe() =>
            $"{(Action == Native.ActionBlock ? "block" : Hard ? "hard permit" : "permit")} in {SubLayer} (weight {Weight})";
    }

    private sealed record Scenario(string Name, Rule[] Rules);

    private sealed record ConnectResult(bool Connected, string Detail);

    public static async Task RunAsync(IPEndPoint target)
    {
        Scenario[] scenarios =
        [
            new Scenario("No filters of ours", []),
            new Scenario("One block", [new Rule("low", 10, Native.ActionBlock, false)]),
            new Scenario("Same sublayer, permit weighs more",
                [new Rule("low", 20, Native.ActionPermit, false), new Rule("low", 10, Native.ActionBlock, false)]),
            new Scenario("Same sublayer, block weighs more",
                [new Rule("low", 20, Native.ActionBlock, false), new Rule("low", 10, Native.ActionPermit, false)]),
            new Scenario("Permit above, block below",
                [new Rule("high", 10, Native.ActionPermit, false), new Rule("low", 10, Native.ActionBlock, false)]),
            new Scenario("Hard permit above, block below",
                [new Rule("high", 10, Native.ActionPermit, true), new Rule("low", 10, Native.ActionBlock, false)]),
            new Scenario("Block above, hard permit below",
                [new Rule("high", 10, Native.ActionBlock, false), new Rule("low", 10, Native.ActionPermit, true)]),
        ];

        Console.WriteLine($"Target {target}, process {Environment.ProcessId} ({Environment.ProcessPath})");
        Console.WriteLine();
        int number = 1;
        foreach (Scenario scenario in scenarios)
        {
            Dictionary<ulong, string> added = new Dictionary<ulong, string>();
            DateTime started = DateTime.Now;
            ConnectResult result;
            using (WfpEngine engine = WfpEngine.Open(dynamicSession: true))
            {
                Dictionary<string, Guid> subLayers = new Dictionary<string, Guid>
                {
                    ["high"] = engine.AddSubLayer("WfpLab high", HighSubLayerWeight),
                    ["low"] = engine.AddSubLayer("WfpLab low", LowSubLayerWeight),
                };
                foreach (Rule rule in scenario.Rules)
                {
                    ulong id = AddRule(engine, subLayers[rule.SubLayer], rule, target);
                    added[id] = rule.Describe();
                }
                result = await TryConnectAsync(target);
            } // The dynamic session ends here and the engine deletes the sublayers and filters.

            string rules = scenario.Rules.Length == 0 ? "" : " [" + string.Join("; ", scenario.Rules.Select(r => r.Describe())) + "]";
            Console.WriteLine($"{number++}. {scenario.Name}{rules}");
            Console.WriteLine($"   {(result.Connected ? "CONNECTED" : "BLOCKED")}: {result.Detail}");
            if (!result.Connected) Console.WriteLine($"   Audit: {await FindBlockingFilterAsync(target, started, added)}");
        }
    }

    private static ulong AddRule(WfpEngine engine, Guid subLayer, Rule rule, IPEndPoint target)
    {
        // The application ID is the process image path in device form, as WFP sees it.
        WfpException.ThrowIfFailed(Native.FwpmGetAppIdFromFileName0(Environment.ProcessPath, out IntPtr appId), "FwpmGetAppIdFromFileName0");
        try
        {
            // IPv4 addresses in WFP conditions are UINT32 in host byte order.
            uint address = BinaryPrimitives.ReadUInt32BigEndian(target.Address.GetAddressBytes());
            Native.FwpmFilterCondition0[] conditions =
            [
                Condition(Native.ConditionAppId, Native.DataTypeByteBlob, appId),
                Condition(Native.ConditionRemoteAddress, Native.DataTypeUInt32, (IntPtr)address),
                Condition(Native.ConditionRemotePort, Native.DataTypeUInt16, (IntPtr)target.Port),
            ];
            uint flags = rule.Hard ? Native.FilterFlagClearActionRight : 0;
            return engine.AddFilter($"WfpLab {rule.Describe()}", Native.LayerAleAuthConnectV4, subLayer, rule.Weight,
                rule.Action, flags, conditions);
        }
        finally
        {
            Native.FwpmFreeMemory0(ref appId);
        }
    }

    private static Native.FwpmFilterCondition0 Condition(Guid field, uint type, IntPtr value) => new Native.FwpmFilterCondition0
    {
        FieldKey = field,
        MatchType = Native.MatchEqual,
        ConditionValue = new Native.FwpValue0 { Type = type, Value = value },
    };

    private static async Task<ConnectResult> TryConnectAsync(IPEndPoint target)
    {
        using Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        long start = Stopwatch.GetTimestamp();
        try
        {
            await socket.ConnectAsync(target, timeout.Token);
            return new ConnectResult(true, $"connected in {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1} ms");
        }
        catch (SocketException ex)
        {
            return new ConnectResult(false,
                $"{ex.SocketErrorCode} (WSA {ex.ErrorCode}) after {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1} ms");
        }
        catch (OperationCanceledException)
        {
            return new ConnectResult(false, "no answer within 5 s");
        }
    }

    private static async Task<string> FindBlockingFilterAsync(IPEndPoint target, DateTime since, Dictionary<ulong, string> added)
    {
        // The audit record is written asynchronously; give it a moment.
        for (int attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                foreach (BlockEvent e in AuditLog.ReadBlocks(TimeSpan.FromMinutes(1)))
                {
                    if (e.ProcessId != (uint)Environment.ProcessId || e.Time < since.AddSeconds(-1)) continue;
                    if (!e.Destination.EndsWith($":{target.Port}", StringComparison.Ordinal)) continue;
                    string name = added.TryGetValue(e.FilterId, out string rule) ? rule : "a filter that is not ours";
                    return $"event {e.EventId} names filter {e.FilterId}: {name}";
                }
            }
            catch (EventLogException ex)
            {
                return $"cannot read the Security log ({ex.Message.Trim()})";
            }
            catch (UnauthorizedAccessException)
            {
                return "cannot read the Security log (run elevated)";
            }
            await Task.Delay(200);
        }
        return "no 5157 event (is \"Filtering Platform Connection\" failure auditing on?)";
    }
}
