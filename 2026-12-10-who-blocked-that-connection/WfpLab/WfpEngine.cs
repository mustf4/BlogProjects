using System.Runtime.InteropServices;

namespace WfpLab;

public sealed record FilterInfo(
    ulong Id, string Name, string Description, uint Flags, Guid? ProviderKey, Guid LayerKey, Guid SubLayerKey,
    ulong Weight, uint ActionType, Guid CalloutKey, IReadOnlyList<Guid> ConditionFields);

public sealed record SubLayerInfo(Guid Key, string Name, ushort Weight, Guid? ProviderKey);

/// <summary>A session with the Base Filtering Engine (BFE), the service that owns all WFP policy.</summary>
internal sealed class WfpEngine : IDisposable
{
    private IntPtr _handle;
    private readonly Dictionary<Guid, SubLayerInfo> _subLayers = new Dictionary<Guid, SubLayerInfo>();
    private readonly Dictionary<Guid, string> _names = new Dictionary<Guid, string>();

    private WfpEngine(IntPtr handle) => _handle = handle;

    /// <summary>
    /// Opens the engine. In a dynamic session, everything this session adds is deleted when the session ends,
    /// including when the process exits or crashes, so experiments cannot leave filters behind.
    /// </summary>
    public static unsafe WfpEngine Open(bool dynamicSession)
    {
        Native.FwpmSession0 session = new Native.FwpmSession0 { Flags = Native.SessionFlagDynamic };
        IntPtr sessionPtr = dynamicSession ? (IntPtr)(&session) : IntPtr.Zero;
        uint rc = Native.FwpmEngineOpen0(null, Native.RpcCAuthnDefault, IntPtr.Zero, sessionPtr, out IntPtr handle);
        WfpException.ThrowIfFailed(rc, "FwpmEngineOpen0");
        return new WfpEngine(handle);
    }

    public List<FilterInfo> GetFilters()
    {
        List<FilterInfo> filters = new List<FilterInfo>();
        WfpException.ThrowIfFailed(Native.FwpmFilterCreateEnumHandle0(_handle, IntPtr.Zero, out IntPtr enumHandle), "FwpmFilterCreateEnumHandle0");
        try
        {
            const uint pageSize = 256;
            while (true)
            {
                WfpException.ThrowIfFailed(Native.FwpmFilterEnum0(_handle, enumHandle, pageSize, out IntPtr entries, out uint count), "FwpmFilterEnum0");
                try
                {
                    for (int i = 0; i < count; i++)
                        filters.Add(ReadFilter(Marshal.ReadIntPtr(entries, i * IntPtr.Size)));
                }
                finally
                {
                    if (entries != IntPtr.Zero) Native.FwpmFreeMemory0(ref entries);
                }
                if (count < pageSize) break;
            }
        }
        finally
        {
            Native.FwpmFilterDestroyEnumHandle0(_handle, enumHandle);
        }
        return filters;
    }

    /// <summary>Looks up a filter by its run-time ID, the number that audit events and net events report.</summary>
    public FilterInfo GetFilter(ulong id)
    {
        uint rc = Native.FwpmFilterGetById0(_handle, id, out IntPtr filter);
        if (rc == 0x80320003) return null; // FWP_E_FILTER_NOT_FOUND: deleted since, e.g. a dynamic session ended
        WfpException.ThrowIfFailed(rc, "FwpmFilterGetById0");
        try
        {
            return ReadFilter(filter);
        }
        finally
        {
            Native.FwpmFreeMemory0(ref filter);
        }
    }

    public SubLayerInfo GetSubLayer(Guid key)
    {
        if (_subLayers.TryGetValue(key, out SubLayerInfo cached)) return cached;
        SubLayerInfo info = new SubLayerInfo(key, $"(unknown sublayer {key})", 0, null);
        if (Native.FwpmSubLayerGetByKey0(_handle, in key, out IntPtr p) == 0)
        {
            try
            {
                Native.FwpmSubLayer0 s = Marshal.PtrToStructure<Native.FwpmSubLayer0>(p);
                info = new SubLayerInfo(key, NameOf(s.DisplayData, key), s.Weight, ReadGuid(s.ProviderKey));
            }
            finally
            {
                Native.FwpmFreeMemory0(ref p);
            }
        }
        _subLayers[key] = info;
        return info;
    }

    public string GetProviderName(Guid? key)
    {
        if (key is not Guid k) return "(no provider)";
        return Cached(k, () =>
        {
            if (Native.FwpmProviderGetByKey0(_handle, in k, out IntPtr p) != 0) return $"(unknown provider {k})";
            try
            {
                return NameOf(Marshal.PtrToStructure<Native.FwpmProvider0>(p).DisplayData, k);
            }
            finally
            {
                Native.FwpmFreeMemory0(ref p);
            }
        });
    }

    public string GetLayerName(Guid key) => Cached(key, () =>
    {
        if (Native.FwpmLayerGetByKey0(_handle, in key, out IntPtr p) != 0) return $"(unknown layer {key})";
        try
        {
            return NameOf(Marshal.PtrToStructure<Native.FwpmLayer0>(p).DisplayData, key);
        }
        finally
        {
            Native.FwpmFreeMemory0(ref p);
        }
    });

    /// <summary>Audit events identify the layer by its 16-bit run-time ID.</summary>
    public string GetLayerName(ushort id)
    {
        if (Native.FwpmLayerGetById0(_handle, id, out IntPtr p) != 0) return $"(layer {id})";
        try
        {
            return Marshal.PtrToStringUni(Marshal.PtrToStructure<Native.FwpmLayer0>(p).DisplayData.Name) ?? $"(layer {id})";
        }
        finally
        {
            Native.FwpmFreeMemory0(ref p);
        }
    }

    /// <summary>
    /// The callout's name and whether its driver is registered. Traffic that matches a terminating callout filter
    /// whose driver is not registered is blocked, unless the filter is flagged permit-if-callout-unregistered.
    /// </summary>
    public string GetCalloutName(Guid key) => Cached(key, () =>
    {
        if (Native.FwpmCalloutGetByKey0(_handle, in key, out IntPtr p) != 0) return $"(callout {key} not found)";
        try
        {
            Native.FwpmCallout0 callout = Marshal.PtrToStructure<Native.FwpmCallout0>(p);
            bool registered = (callout.Flags & Native.CalloutFlagRegistered) != 0;
            return $"{NameOf(callout.DisplayData, key)} [driver {(registered ? "registered" : "NOT registered")}]";
        }
        finally
        {
            Native.FwpmFreeMemory0(ref p);
        }
    });

    public Guid AddSubLayer(string name, ushort weight)
    {
        IntPtr namePtr = Marshal.StringToHGlobalUni(name);
        try
        {
            Native.FwpmSubLayer0 subLayer = new Native.FwpmSubLayer0 { SubLayerKey = Guid.NewGuid(), Weight = weight };
            subLayer.DisplayData.Name = namePtr;
            WfpException.ThrowIfFailed(Native.FwpmSubLayerAdd0(_handle, in subLayer, IntPtr.Zero), "FwpmSubLayerAdd0");
            return subLayer.SubLayerKey;
        }
        finally
        {
            Marshal.FreeHGlobal(namePtr);
        }
    }

    /// <summary>Adds a filter with an exact 64-bit weight. The engine copies everything, so the memory is freed here.</summary>
    public ulong AddFilter(string name, Guid layer, Guid subLayer, ulong weight, uint action, uint flags,
        Native.FwpmFilterCondition0[] conditions)
    {
        int conditionSize = Marshal.SizeOf<Native.FwpmFilterCondition0>();
        IntPtr namePtr = Marshal.StringToHGlobalUni(name);
        IntPtr weightPtr = Marshal.AllocHGlobal(sizeof(ulong));
        IntPtr conditionsPtr = Marshal.AllocHGlobal(conditionSize * conditions.Length);
        try
        {
            Marshal.WriteInt64(weightPtr, (long)weight);
            for (int i = 0; i < conditions.Length; i++)
                Marshal.StructureToPtr(conditions[i], conditionsPtr + i * conditionSize, false);

            Native.FwpmFilter0 filter = new Native.FwpmFilter0
            {
                Flags = flags,
                LayerKey = layer,
                SubLayerKey = subLayer,
                Weight = new Native.FwpValue0 { Type = Native.DataTypeUInt64, Value = weightPtr },
                NumFilterConditions = (uint)conditions.Length,
                FilterCondition = conditionsPtr,
                Action = new Native.FwpmAction0 { Type = action },
            };
            filter.DisplayData.Name = namePtr;
            WfpException.ThrowIfFailed(Native.FwpmFilterAdd0(_handle, in filter, IntPtr.Zero, out ulong id), "FwpmFilterAdd0");
            return id;
        }
        finally
        {
            Marshal.FreeHGlobal(conditionsPtr);
            Marshal.FreeHGlobal(weightPtr);
            Marshal.FreeHGlobal(namePtr);
        }
    }

    public void Dispose()
    {
        if (_handle == IntPtr.Zero) return;
        Native.FwpmEngineClose0(_handle);
        _handle = IntPtr.Zero;
    }

    private static FilterInfo ReadFilter(IntPtr p)
    {
        Native.FwpmFilter0 f = Marshal.PtrToStructure<Native.FwpmFilter0>(p);
        int conditionSize = Marshal.SizeOf<Native.FwpmFilterCondition0>();
        List<Guid> fields = new List<Guid>((int)f.NumFilterConditions);
        for (int i = 0; i < f.NumFilterConditions; i++)
            fields.Add(Marshal.PtrToStructure<Native.FwpmFilterCondition0>(f.FilterCondition + i * conditionSize).FieldKey);

        return new FilterInfo(
            f.FilterId,
            Marshal.PtrToStringUni(f.DisplayData.Name) ?? "",
            Marshal.PtrToStringUni(f.DisplayData.Description) ?? "",
            f.Flags,
            ReadGuid(f.ProviderKey),
            f.LayerKey,
            f.SubLayerKey,
            ReadUInt64(f.EffectiveWeight),
            f.Action.Type,
            f.Action.FilterTypeOrCalloutKey,
            fields);
    }

    private static ulong ReadUInt64(Native.FwpValue0 value) => value.Type switch
    {
        Native.DataTypeUInt8 => (byte)value.Value,
        Native.DataTypeUInt16 => (ushort)value.Value,
        Native.DataTypeUInt32 => (uint)value.Value,
        Native.DataTypeUInt64 when value.Value != IntPtr.Zero => (ulong)Marshal.ReadInt64(value.Value),
        _ => 0,
    };

    private static Guid? ReadGuid(IntPtr p) => p == IntPtr.Zero ? null : Marshal.PtrToStructure<Guid>(p);

    private static string NameOf(Native.FwpmDisplayData0 display, Guid key)
    {
        string name = Marshal.PtrToStringUni(display.Name);
        return string.IsNullOrEmpty(name) ? key.ToString() : name;
    }

    private string Cached(Guid key, Func<string> load)
    {
        if (!_names.TryGetValue(key, out string name))
        {
            name = load();
            _names[key] = name;
        }
        return name;
    }
}
