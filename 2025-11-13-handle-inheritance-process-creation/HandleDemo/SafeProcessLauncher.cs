using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

// Starts a child process that inherits exactly the handles you list, and nothing else.
// The child is placed in a job object at creation time, so it cannot outlive the job.
public static class SafeProcessLauncher
{
    public static ChildProcess Start(string applicationPath, string arguments, IReadOnlyList<SafeHandle> handlesToInherit, SafeHandle job)
    {
        if (!Path.IsPathFullyQualified(applicationPath))
            throw new ArgumentException("Use a full path, never a name the system has to search for.", nameof(applicationPath));

        List<SafeHandle> refs = new List<SafeHandle>(handlesToInherit) { job };
        List<SafeHandle> acquired = new List<SafeHandle>();
        IntPtr attributeList = IntPtr.Zero;
        IntPtr handleArray = IntPtr.Zero;
        IntPtr jobArray = IntPtr.Zero;
        try
        {
            foreach (SafeHandle handle in refs)
            {
                bool success = false;
                handle.DangerousAddRef(ref success);   // keep every handle open until CreateProcess returns
                acquired.Add(handle);
            }

            int attributeCount = handlesToInherit.Count > 0 ? 2 : 1;
            IntPtr size = IntPtr.Zero;
            InitializeProcThreadAttributeList(IntPtr.Zero, attributeCount, 0, ref size);
            attributeList = Marshal.AllocHGlobal(size);
            if (!InitializeProcThreadAttributeList(attributeList, attributeCount, 0, ref size))
                throw new Win32Exception();

            if (handlesToInherit.Count > 0)
            {
                // Listed handles must be inheritable themselves; the list then limits inheritance to them.
                handleArray = Marshal.AllocHGlobal(IntPtr.Size * handlesToInherit.Count);
                for (int i = 0; i < handlesToInherit.Count; i++)
                    Marshal.WriteIntPtr(handleArray, i * IntPtr.Size, handlesToInherit[i].DangerousGetHandle());
                if (!UpdateProcThreadAttribute(attributeList, 0, PROC_THREAD_ATTRIBUTE_HANDLE_LIST, handleArray,
                        IntPtr.Size * handlesToInherit.Count, IntPtr.Zero, IntPtr.Zero))
                    throw new Win32Exception();
            }

            jobArray = Marshal.AllocHGlobal(IntPtr.Size);
            Marshal.WriteIntPtr(jobArray, job.DangerousGetHandle());
            if (!UpdateProcThreadAttribute(attributeList, 0, PROC_THREAD_ATTRIBUTE_JOB_LIST, jobArray,
                    IntPtr.Size, IntPtr.Zero, IntPtr.Zero))
                throw new Win32Exception();

            STARTUPINFOEX startupInfo = new STARTUPINFOEX { lpAttributeList = attributeList };
            startupInfo.StartupInfo.cb = Marshal.SizeOf<STARTUPINFOEX>();
            StringBuilder commandLine = new StringBuilder($"\"{applicationPath}\" {arguments}");

            // bInheritHandles must be TRUE for the handle list to apply. With an empty list, pass FALSE.
            if (!CreateProcess(applicationPath, commandLine, IntPtr.Zero, IntPtr.Zero,
                    bInheritHandles: handlesToInherit.Count > 0, EXTENDED_STARTUPINFO_PRESENT,
                    IntPtr.Zero, null, ref startupInfo, out PROCESS_INFORMATION info))
                throw new Win32Exception();

            CloseHandle(info.hThread);
            return new ChildProcess(new SafeProcessHandle(info.hProcess, ownsHandle: true), info.dwProcessId);
        }
        finally
        {
            if (attributeList != IntPtr.Zero)
            {
                DeleteProcThreadAttributeList(attributeList);
                Marshal.FreeHGlobal(attributeList);
            }
            if (handleArray != IntPtr.Zero) Marshal.FreeHGlobal(handleArray);
            if (jobArray != IntPtr.Zero) Marshal.FreeHGlobal(jobArray);
            foreach (SafeHandle handle in acquired) handle.DangerousRelease();
        }
    }

    private const uint EXTENDED_STARTUPINFO_PRESENT = 0x00080000;
    private static readonly IntPtr PROC_THREAD_ATTRIBUTE_HANDLE_LIST = 0x00020002;
    private static readonly IntPtr PROC_THREAD_ATTRIBUTE_JOB_LIST = 0x0002000D;

    [StructLayout(LayoutKind.Sequential)]
    private struct STARTUPINFO
    {
        public int cb;
        public IntPtr lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct STARTUPINFOEX
    {
        public STARTUPINFO StartupInfo;
        public IntPtr lpAttributeList;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION
    {
        public IntPtr hProcess, hThread;
        public int dwProcessId, dwThreadId;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool InitializeProcThreadAttributeList(IntPtr lpAttributeList, int dwAttributeCount, int dwFlags, ref IntPtr lpSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateProcThreadAttribute(IntPtr lpAttributeList, uint dwFlags, IntPtr attribute,
        IntPtr lpValue, IntPtr cbSize, IntPtr lpPreviousValue, IntPtr lpReturnSize);

    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(IntPtr lpAttributeList);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcess(string lpApplicationName, StringBuilder lpCommandLine,
        IntPtr lpProcessAttributes, IntPtr lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags,
        IntPtr lpEnvironment, string? lpCurrentDirectory, ref STARTUPINFOEX lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr hObject);
}

public sealed class ChildProcess(SafeProcessHandle handle, int id) : IDisposable
{
    public int Id { get; } = id;

    public SafeProcessHandle Handle => handle;

    public int WaitForExit()
    {
        WaitForSingleObject(handle, Timeout.Infinite);
        GetExitCodeProcess(handle, out int exitCode);
        return exitCode;
    }

    public void Dispose() => handle.Dispose();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(SafeProcessHandle hHandle, int dwMilliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(SafeProcessHandle hProcess, out int lpExitCode);
}
