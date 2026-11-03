using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

public enum SignatureStatus { Valid, NotSigned, Untrusted, Revoked, RevocationUnknown, Expired, Invalid }

public sealed record SignatureCheck(SignatureStatus Status, string? Publisher, string? Thumbprint);

public static class Authenticode
{
    private static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
    private static readonly IntPtr NoUserInteraction = new(-1);   // INVALID_HANDLE_VALUE

    private const uint WTD_UI_NONE = 2;
    private const uint WTD_REVOKE_WHOLECHAIN = 1;
    private const uint WTD_CHOICE_FILE = 1;
    private const uint WTD_STATEACTION_VERIFY = 1;
    private const uint WTD_STATEACTION_CLOSE = 2;
    private const uint WTD_REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT = 0x80;
    private const uint WTD_CACHE_ONLY_URL_RETRIEVAL = 0x1000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WINTRUST_FILE_INFO
    {
        public uint cbStruct;
        public string pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WINTRUST_DATA
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }

    [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
    private static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref WINTRUST_DATA data);

    public static SignatureCheck Verify(string path, bool allowNetworkRevocationCheck)
    {
        // Keep the file open and deny writes, so the file we verify is the file we describe.
        using FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        WINTRUST_FILE_INFO fileInfo = new WINTRUST_FILE_INFO
        {
            cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
            pcwszFilePath = path,
            hFile = file.SafeFileHandle.DangerousGetHandle(),
        };
        IntPtr filePtr = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
        Marshal.StructureToPtr(fileInfo, filePtr, false);

        WINTRUST_DATA data = new WINTRUST_DATA
        {
            cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
            dwUIChoice = WTD_UI_NONE,
            fdwRevocationChecks = WTD_REVOKE_WHOLECHAIN,
            dwUnionChoice = WTD_CHOICE_FILE,
            pFile = filePtr,
            dwStateAction = WTD_STATEACTION_VERIFY,
            dwProvFlags = WTD_REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT | (allowNetworkRevocationCheck ? 0 : WTD_CACHE_ONLY_URL_RETRIEVAL),
        };
        Guid action = GenericVerifyV2;

        try
        {
            SignatureStatus status = ToStatus(WinVerifyTrust(NoUserInteraction, ref action, ref data));
            if (status != SignatureStatus.Valid)
                return new(status, null, null);

            // Only after verification succeeded is the embedded certificate known to be the signer's.
            // CreateFromSignedFile is obsolete since .NET 9 (SYSLIB0057), but X509CertificateLoader
            // has no equivalent for reading the signer of a signed file, so the warning is suppressed here.
#pragma warning disable SYSLIB0057
            using X509Certificate2 signer = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
            return new(status, signer.GetNameInfo(X509NameType.SimpleName, false), signer.Thumbprint);
        }
        finally
        {
            data.dwStateAction = WTD_STATEACTION_CLOSE;
            WinVerifyTrust(NoUserInteraction, ref action, ref data);
            Marshal.DestroyStructure<WINTRUST_FILE_INFO>(filePtr);
            Marshal.FreeHGlobal(filePtr);
        }
    }

    private static SignatureStatus ToStatus(int result) => unchecked((uint)result) switch
    {
        0 => SignatureStatus.Valid,
        0x800B0100 => SignatureStatus.NotSigned,           // TRUST_E_NOSIGNATURE
        0x800B010C => SignatureStatus.Revoked,             // CERT_E_REVOKED
        0x800B010E => SignatureStatus.RevocationUnknown,   // CERT_E_REVOCATION_FAILURE
        0x800B0101 => SignatureStatus.Expired,             // CERT_E_EXPIRED, with no valid timestamp
        0x800B0109 or 0x800B010A or 0x800B0111 or 0x800B0004 => SignatureStatus.Untrusted,
        _ => SignatureStatus.Invalid,                       // includes TRUST_E_BAD_DIGEST: changed after signing
    };
}
