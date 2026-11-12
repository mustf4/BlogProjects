namespace WfpLab;

public static class Commands
{
    private static readonly Dictionary<string, Guid> Layers = new Dictionary<string, Guid>
    {
        ["connect-v4"] = Native.LayerAleAuthConnectV4,
        ["recv-accept-v4"] = Native.LayerAleAuthRecvAcceptV4,
    };

    /// <summary>The sublayers of one layer, highest weight first: the order in which WFP arbitrates them.</summary>
    public static void Summary(string layerName)
    {
        Guid layer = Layers[layerName];
        using WfpEngine engine = WfpEngine.Open(dynamicSession: false);
        List<FilterInfo> all = engine.GetFilters();
        List<FilterInfo> inLayer = all.Where(f => f.LayerKey == layer).ToList();

        int layers = all.Select(f => f.LayerKey).Distinct().Count();
        int providers = all.Where(f => f.ProviderKey.HasValue).Select(f => f.ProviderKey.Value).Distinct().Count();
        Console.WriteLine($"Engine: {all.Count:N0} filters in {layers} layers, from {providers} providers " +
            $"({all.Count(f => !f.ProviderKey.HasValue):N0} filters have no provider)");
        Console.WriteLine($"Layer {engine.GetLayerName(layer)}: {inLayer.Count:N0} filters");
        Console.WriteLine();
        Console.WriteLine($"{"Weight",-8} {"Filters",7} {"Permit",7} {"Block",6} {"Callout",8}  Sublayer / provider");

        foreach (IGrouping<Guid, FilterInfo> group in inLayer.GroupBy(f => f.SubLayerKey)
                     .OrderByDescending(g => engine.GetSubLayer(g.Key).Weight))
        {
            SubLayerInfo sub = engine.GetSubLayer(group.Key);
            int permits = group.Count(f => f.ActionType == Native.ActionPermit);
            int blocks = group.Count(f => f.ActionType == Native.ActionBlock);
            int callouts = group.Count(f => (f.ActionType & Native.ActionFlagCallout) != 0);
            Console.WriteLine($"0x{sub.Weight:X4}   {group.Count(),7} {permits,7} {blocks,6} {callouts,8}  " +
                $"{sub.Name} / {engine.GetProviderName(sub.ProviderKey)}");
        }

        Console.WriteLine();
        Console.WriteLine("Hard permits and callouts in this layer (the filters that can overrule the rest):");
        foreach (FilterInfo f in inLayer.Where(f => IsHardPermit(f) || (f.ActionType & Native.ActionFlagCallout) != 0)
                     .OrderByDescending(f => engine.GetSubLayer(f.SubLayerKey).Weight).ThenByDescending(f => f.Weight))
            Console.WriteLine($"  {f.Id,8}  {DescribeAction(engine, f),-48} {f.Name}");
    }

    public static void ExplainFilter(ulong id)
    {
        using WfpEngine engine = WfpEngine.Open(dynamicSession: false);
        FilterInfo filter = engine.GetFilter(id);
        if (filter == null)
        {
            Console.WriteLine($"No filter {id}. A run-time ID names the filter as it exists now; a filter added again gets a new one.");
            return;
        }
        Print(engine, filter);
    }

    /// <summary>Recent block audits, each resolved to the filter, sublayer and provider that decided it.</summary>
    public static void Blocked(TimeSpan window)
    {
        List<BlockEvent> events = AuditLog.ReadBlocks(window);
        if (events.Count == 0)
        {
            Console.WriteLine($"No 5157 or 5152 events in the last {window.TotalMinutes:N0} minutes. Failure auditing for " +
                "\"Filtering Platform Connection\" and \"Filtering Platform Packet Drop\" is off by default; " +
                "WFP's own net events are not: netsh wfp show netevents timewindow=3600");
            return;
        }

        using WfpEngine engine = WfpEngine.Open(dynamicSession: false);
        foreach (BlockEvent e in events)
        {
            Console.WriteLine($"{e.Time:HH:mm:ss} {e.EventId} {e.Direction} pid {e.ProcessId} {Path.GetFileName(e.Application)} " +
                $"{e.Source} -> {e.Destination} proto {e.Protocol} at {engine.GetLayerName(e.LayerId)}");
            FilterInfo filter = engine.GetFilter(e.FilterId);
            if (filter == null) Console.WriteLine($"    filter {e.FilterId} no longer exists");
            else Print(engine, filter, indent: "    ");
        }
    }

    private static void Print(WfpEngine engine, FilterInfo f, string indent = "")
    {
        SubLayerInfo sub = engine.GetSubLayer(f.SubLayerKey);
        IEnumerable<string> fields = f.ConditionFields.Select(c => Native.ConditionNames.GetValueOrDefault(c, c.ToString()));
        Console.WriteLine($"{indent}Filter {f.Id}: {f.Name}");
        if (f.Description.Length > 0) Console.WriteLine($"{indent}  Description: {f.Description}");
        Console.WriteLine($"{indent}  Provider:    {engine.GetProviderName(f.ProviderKey)}");
        Console.WriteLine($"{indent}  Layer:       {engine.GetLayerName(f.LayerKey)}");
        Console.WriteLine($"{indent}  Sublayer:    {sub.Name} (weight 0x{sub.Weight:X4}, provider {engine.GetProviderName(sub.ProviderKey)})");
        Console.WriteLine($"{indent}  Weight:      0x{f.Weight:X16}");
        Console.WriteLine($"{indent}  Action:      {DescribeAction(engine, f)}");
        Console.WriteLine($"{indent}  Flags:       {DescribeFlags(f.Flags)}");
        Console.WriteLine($"{indent}  Matches on:  {(f.ConditionFields.Count == 0 ? "all traffic in the layer" : string.Join(", ", fields))}");
    }

    private static bool IsHardPermit(FilterInfo f) =>
        f.ActionType == Native.ActionPermit && (f.Flags & Native.FilterFlagClearActionRight) != 0;

    private static string DescribeAction(WfpEngine engine, FilterInfo f) => f.ActionType switch
    {
        Native.ActionBlock => "block (hard: a lower sublayer cannot permit it)",
        Native.ActionPermit when IsHardPermit(f) => "hard permit (only a callout veto overrides it)",
        Native.ActionPermit => "soft permit (a lower sublayer can still block)",
        Native.ActionCalloutTerminating => $"callout, decides: {engine.GetCalloutName(f.CalloutKey)}",
        Native.ActionCalloutInspection => $"callout, inspects only: {engine.GetCalloutName(f.CalloutKey)}",
        Native.ActionCalloutUnknown => $"callout, may decide: {engine.GetCalloutName(f.CalloutKey)}",
        _ => $"0x{f.ActionType:X}",
    };

    private static string DescribeFlags(uint flags)
    {
        List<string> names = new List<string>();
        if ((flags & Native.FilterFlagPersistent) != 0) names.Add("persistent");
        if ((flags & Native.FilterFlagBootTime) != 0) names.Add("boot-time");
        if ((flags & Native.FilterFlagHasProviderContext) != 0) names.Add("has-provider-context");
        if ((flags & Native.FilterFlagClearActionRight) != 0) names.Add("clear-action-right");
        if ((flags & Native.FilterFlagPermitIfCalloutUnregistered) != 0) names.Add("permit-if-callout-unregistered");
        if ((flags & Native.FilterFlagDisabled) != 0) names.Add("disabled");
        return names.Count == 0 ? $"none (0x{flags:X})" : $"{string.Join(", ", names)} (0x{flags:X})";
    }
}
