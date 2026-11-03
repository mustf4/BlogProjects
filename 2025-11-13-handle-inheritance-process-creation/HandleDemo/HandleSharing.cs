using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

public static class HandleSharing
{
    private const uint FILE_GENERIC_READ = 0x00120089;

    // Gives one specific process read-only access to a file the caller has open, without inheritance.
    // The returned value is meaningful only inside the target process; send it over your IPC channel.
    // The target handle needs PROCESS_DUP_HANDLE, which you hold for a child you created yourself.
    public static nint DuplicateReadOnlyInto(SafeFileHandle file, SafeProcessHandle target)
    {
        if (!DuplicateHandle(GetCurrentProcess(), file, target, out nint remote, FILE_GENERIC_READ, bInheritHandle: false, dwOptions: 0))
            throw new Win32Exception();
        return remote;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DuplicateHandle(IntPtr hSourceProcessHandle, SafeHandle hSourceHandle,
        SafeProcessHandle hTargetProcessHandle, out nint lpTargetHandle, uint dwDesiredAccess, bool bInheritHandle, uint dwOptions);
}
