using System.Runtime.InteropServices;

namespace WfpLab;

// The WFP management API (fwpuclnt.dll). Signatures from fwpmu.h; structures and constants from fwpmtypes.h
// and fwptypes.h in the Windows SDK (10.0.26100). Pointers stay IntPtr: every structure here is blittable,
// so the layout is the C layout on x64 and ARM64.
internal static partial class Native
{
    private const string Fwpuclnt = "fwpuclnt.dll";

    public const uint RpcCAuthnDefault = 0xFFFFFFFF;
    public const uint SessionFlagDynamic = 0x00000001;

    public const uint FilterFlagPersistent = 0x00000001;
    public const uint FilterFlagBootTime = 0x00000002;
    public const uint FilterFlagHasProviderContext = 0x00000004;
    public const uint FilterFlagClearActionRight = 0x00000008;
    public const uint FilterFlagPermitIfCalloutUnregistered = 0x00000010;
    public const uint FilterFlagDisabled = 0x00000020;

    public const uint CalloutFlagRegistered = 0x00040000;

    public const uint ActionFlagCallout = 0x00004000;
    public const uint ActionBlock = 0x00001001;
    public const uint ActionPermit = 0x00001002;
    public const uint ActionCalloutTerminating = 0x00005003;
    public const uint ActionCalloutInspection = 0x00006004;
    public const uint ActionCalloutUnknown = 0x00004005;

    public const uint DataTypeUInt8 = 1;
    public const uint DataTypeUInt16 = 2;
    public const uint DataTypeUInt32 = 3;
    public const uint DataTypeUInt64 = 4;
    public const uint DataTypeByteBlob = 12;

    public const uint MatchEqual = 0;

    public static readonly Guid LayerAleAuthConnectV4 = new Guid("c38d57d1-05a7-4c33-904f-7fbceee60e82");
    public static readonly Guid LayerAleAuthRecvAcceptV4 = new Guid("e1cd9fe7-f4b5-4273-96c0-592e487b8650");

    public static readonly Guid ConditionAppId = new Guid("d78e1e87-8644-4ea5-9437-d809ecefc971");
    public static readonly Guid ConditionRemoteAddress = new Guid("b235ae9a-1d64-49b8-a44c-5ff3d9095045");
    public static readonly Guid ConditionRemotePort = new Guid("c35a604d-d22b-4e1a-91b4-68f674ee674b");

    // The condition fields a filter matches on most often; others print as their GUID.
    public static readonly Dictionary<Guid, string> ConditionNames = new Dictionary<Guid, string>
    {
        [ConditionAppId] = "application",
        [ConditionRemoteAddress] = "remote address",
        [ConditionRemotePort] = "remote port",
        [new Guid("3971ef2b-623e-4f9a-8cb1-6e79b806b9a7")] = "protocol",
        [new Guid("af043a0a-b34d-4f86-979c-c90371af6e66")] = "user",
        [new Guid("0c1ba1af-5765-453f-af22-a8f791ac775b")] = "local port",
        [new Guid("632ce23b-5167-435c-86d7-e903684aa80c")] = "flags",
        [new Guid("d7ff9a56-cdaa-472b-84db-d23963c1d1bf")] = "network profile",
    };

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmDisplayData0
    {
        public IntPtr Name;
        public IntPtr Description;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpByteBlob
    {
        public uint Size;
        public IntPtr Data;
    }

    // FWP_VALUE0 and FWP_CONDITION_VALUE0: a type tag and a pointer-sized union. Values of 32 bits or less
    // sit in the low bytes of the union; anything larger (UINT64, blobs, strings) is a pointer.
    [StructLayout(LayoutKind.Sequential)]
    public struct FwpValue0
    {
        public uint Type;
        public IntPtr Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmAction0
    {
        public uint Type;
        public Guid FilterTypeOrCalloutKey;
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public struct FwpmFilterContext
    {
        [FieldOffset(0)] public ulong RawContext;
        [FieldOffset(0)] public Guid ProviderContextKey;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmFilter0
    {
        public Guid FilterKey;
        public FwpmDisplayData0 DisplayData;
        public uint Flags;
        public IntPtr ProviderKey;
        public FwpByteBlob ProviderData;
        public Guid LayerKey;
        public Guid SubLayerKey;
        public FwpValue0 Weight;
        public uint NumFilterConditions;
        public IntPtr FilterCondition;
        public FwpmAction0 Action;
        public FwpmFilterContext Context;
        public IntPtr Reserved;
        public ulong FilterId;
        public FwpValue0 EffectiveWeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmFilterCondition0
    {
        public Guid FieldKey;
        public uint MatchType;
        public FwpValue0 ConditionValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmSubLayer0
    {
        public Guid SubLayerKey;
        public FwpmDisplayData0 DisplayData;
        public uint Flags;
        public IntPtr ProviderKey;
        public FwpByteBlob ProviderData;
        public ushort Weight;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmProvider0
    {
        public Guid ProviderKey;
        public FwpmDisplayData0 DisplayData;
        public uint Flags;
        public FwpByteBlob ProviderData;
        public IntPtr ServiceName;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmLayer0
    {
        public Guid LayerKey;
        public FwpmDisplayData0 DisplayData;
        public uint Flags;
        public uint NumFields;
        public IntPtr Field;
        public Guid DefaultSubLayerKey;
        public ushort LayerId;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmCallout0
    {
        public Guid CalloutKey;
        public FwpmDisplayData0 DisplayData;
        public uint Flags;
        public IntPtr ProviderKey;
        public FwpByteBlob ProviderData;
        public Guid ApplicableLayer;
        public uint CalloutId;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FwpmSession0
    {
        public Guid SessionKey;
        public FwpmDisplayData0 DisplayData;
        public uint Flags;
        public uint TxnWaitTimeoutInMSec;
        public uint ProcessId;
        public IntPtr Sid;
        public IntPtr Username;
        public int KernelMode;
    }

    [LibraryImport(Fwpuclnt, StringMarshalling = StringMarshalling.Utf16)]
    public static partial uint FwpmEngineOpen0(string serverName, uint authnService, IntPtr authIdentity, IntPtr session, out IntPtr engineHandle);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmEngineClose0(IntPtr engineHandle);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmFilterGetById0(IntPtr engineHandle, ulong id, out IntPtr filter);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmFilterCreateEnumHandle0(IntPtr engineHandle, IntPtr enumTemplate, out IntPtr enumHandle);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmFilterEnum0(IntPtr engineHandle, IntPtr enumHandle, uint numEntriesRequested, out IntPtr entries, out uint numEntriesReturned);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmFilterDestroyEnumHandle0(IntPtr engineHandle, IntPtr enumHandle);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmSubLayerGetByKey0(IntPtr engineHandle, in Guid key, out IntPtr subLayer);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmProviderGetByKey0(IntPtr engineHandle, in Guid key, out IntPtr provider);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmLayerGetByKey0(IntPtr engineHandle, in Guid key, out IntPtr layer);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmLayerGetById0(IntPtr engineHandle, ushort id, out IntPtr layer);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmCalloutGetByKey0(IntPtr engineHandle, in Guid key, out IntPtr callout);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmSubLayerAdd0(IntPtr engineHandle, in FwpmSubLayer0 subLayer, IntPtr securityDescriptor);

    [LibraryImport(Fwpuclnt)]
    public static partial uint FwpmFilterAdd0(IntPtr engineHandle, in FwpmFilter0 filter, IntPtr securityDescriptor, out ulong id);

    [LibraryImport(Fwpuclnt, StringMarshalling = StringMarshalling.Utf16)]
    public static partial uint FwpmGetAppIdFromFileName0(string fileName, out IntPtr appId);

    [LibraryImport(Fwpuclnt)]
    public static partial void FwpmFreeMemory0(ref IntPtr p);
}

internal sealed class WfpException(string operation, uint code)
    : Exception($"{operation} failed with 0x{code:X8}{Describe(code)}")
{
    public uint Code { get; } = code;

    public static void ThrowIfFailed(uint code, string operation)
    {
        if (code != 0) throw new WfpException(operation, code);
    }

    private static string Describe(uint code) => code switch
    {
        5 => " (access denied: run elevated)",
        0x80320001 => " (FWP_E_CALLOUT_NOT_FOUND)",
        0x80320003 => " (FWP_E_FILTER_NOT_FOUND)",
        0x80320004 => " (FWP_E_LAYER_NOT_FOUND)",
        0x80320007 => " (FWP_E_SUBLAYER_NOT_FOUND)",
        0x80320009 => " (FWP_E_ALREADY_EXISTS)",
        _ => "",
    };
}
