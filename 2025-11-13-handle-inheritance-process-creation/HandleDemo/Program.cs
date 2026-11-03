using System.Diagnostics;
using Microsoft.Win32.SafeHandles;

if (args is ["child", string value])
{
    // The child only knows a number. If the handle was inherited, the number refers to the parent's open file.
    try
    {
        using FileStream stream = new FileStream(new SafeFileHandle((nint)long.Parse(value), ownsHandle: false), FileAccess.Read);
        _ = new StreamReader(stream).ReadToEnd();
        Thread.Sleep(2000);   // keep running for a while, like a long-lived helper
        return 0;
    }
    catch (Exception)
    {
        return 1;
    }
}

string self = Environment.ProcessPath!;
string secret = Path.Combine(Path.GetTempPath(), $"handle-demo-{Environment.ProcessId}.txt");
using SafeFileHandle job = JobObject.CreateKillOnClose();

Demo("Process.Start", handle =>
{
    Process child = Process.Start(self, $"child {handle}");
    return () => { child.WaitForExit(); return child.ExitCode; };
});

Demo("SafeProcessLauncher, empty handle list", handle =>
{
    ChildProcess child = SafeProcessLauncher.Start(self, $"child {handle}", [], job);
    return () => { using (child) return child.WaitForExit(); };
});
return 0;

void Demo(string title, Func<nint, Func<int>> start)
{
    Console.WriteLine(title);
    File.WriteAllText(secret, "Server=db01;Password=example");
    Func<int> waitForChild;

    // FileShare.Inheritable marks the handle inheritable. Native code and P/Invoke can do the same invisibly.
    using (FileStream file = new FileStream(secret, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Inheritable))
    {
        nint handle = file.SafeFileHandle.DangerousGetHandle();
        Console.WriteLine($"  parent: opened the file, handle {handle}, inheritable: {HandleInheritance.IsInheritable(file.SafeFileHandle)}");
        waitForChild = start(handle);
    }
    Console.WriteLine("  parent: closed its own handle");
    TryDelete("  parent: delete right away");

    int exitCode = waitForChild();
    Console.WriteLine(exitCode == 0
        ? "  child: read the file through the inherited handle"
        : "  child: the handle number means nothing in the child");
    TryDelete("  parent: delete after the child exited");
}

void TryDelete(string label)
{
    if (!File.Exists(secret))
    {
        Console.WriteLine($"{label}: already deleted");
        return;
    }
    try
    {
        File.Delete(secret);
        Console.WriteLine($"{label}: deleted");
    }
    catch (IOException ex)
    {
        Console.WriteLine($"{label}: failed, {ex.Message}");
    }
}
