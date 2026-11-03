using System.ComponentModel;
using System.Runtime.InteropServices;

// Process-wide loader restrictions. Call as early as possible: they apply to DLLs loaded afterwards,
// not to the imports Windows resolved before Main started.
public static class ImageLoadPolicy
{
    private const int ProcessImageLoadPolicy = 10;
    private const uint NoRemoteImages = 0x1;               // no DLLs from network shares or WebDAV
    private const uint NoLowMandatoryLabelImages = 0x2;    // no DLLs that low-integrity processes could have written
    private const uint PreferSystem32Images = 0x4;         // a DLL that exists in System32 is loaded from there first

    public static void Apply()
    {
        uint policy = NoRemoteImages | NoLowMandatoryLabelImages | PreferSystem32Images;
        if (!SetProcessMitigationPolicy(ProcessImageLoadPolicy, ref policy, sizeof(uint)))
            throw new Win32Exception();
    }

    public static uint Current()
    {
        if (!GetProcessMitigationPolicy(GetCurrentProcess(), ProcessImageLoadPolicy, out uint policy, sizeof(uint)))
            throw new Win32Exception();
        return policy;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessMitigationPolicy(int policy, ref uint buffer, nint length);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessMitigationPolicy(nint process, int policy, out uint buffer, nint length);

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();
}
