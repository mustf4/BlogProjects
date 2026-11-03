using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

// Impersonates a copy of the current user's own token, so the demo needs no privileges and changes nothing.
// What matters is whether a thread is impersonating at all, not whose identity it is.
using WindowsIdentity self = WindowsIdentity.GetCurrent(TokenAccessLevels.MaximumAllowed);
static string Who() => WindowsIdentity.GetCurrent().ImpersonationLevel == TokenImpersonationLevel.None
    ? "process identity"
    : "impersonated identity";

Console.WriteLine("1. Raw ImpersonateLoggedOnUser across an await");
Thread starter = new Thread(() =>
{
    ImpersonateAndAwaitAsync().GetAwaiter().GetResult();
    Console.WriteLine($"   starting thread {Environment.CurrentManagedThreadId} afterwards: {Who()}");
});
starter.Start();
starter.Join();

async Task ImpersonateAndAwaitAsync()
{
    ImpersonateLoggedOnUser(self.AccessToken);
    Console.WriteLine($"   before await, thread {Environment.CurrentManagedThreadId}: {Who()}");
    await Task.Delay(100);
    Console.WriteLine($"   after await,  thread {Environment.CurrentManagedThreadId}: {Who()}");
    RevertToSelf();   // reverts the thread we are on now, not the one that started impersonating
}

Console.WriteLine("2. A worker thread that forgot to revert");
using (Worker worker = new Worker())
{
    worker.Run("request A", () => ImpersonateLoggedOnUser(self.AccessToken));   // no RevertToSelf
    worker.Run("request B", () => { });                                            // unrelated work, same thread
}

Console.WriteLine("3. RunImpersonatedAsync across an await");
await WindowsIdentity.RunImpersonatedAsync(self.AccessToken, async () =>
{
    Console.WriteLine($"   before await: {Who()}");
    await Task.Delay(100);
    Console.WriteLine($"   after await:  {Who()}");
});
Console.WriteLine($"   after the call: {Who()}");

Console.WriteLine("4. The synchronous overload with an async lambda");
Task pending = WindowsIdentity.RunImpersonated(self.AccessToken, async () =>
{
    await Task.Delay(100);
    Console.WriteLine($"   continuation, after RunImpersonated returned: {Who()}");
});
Console.WriteLine($"   RunImpersonated returned: {Who()}");
await pending;

[DllImport("advapi32.dll", SetLastError = true)]
static extern bool ImpersonateLoggedOnUser(SafeAccessTokenHandle token);

[DllImport("advapi32.dll", SetLastError = true)]
static extern bool RevertToSelf();

// A single dedicated thread that runs queued requests, like a thread pool thread does.
sealed class Worker : IDisposable
{
    private readonly BlockingCollection<(string Name, Action Work)> _queue = new();
    private readonly Thread _thread;

    public Worker()
    {
        _thread = new Thread(() =>
        {
            foreach ((string name, Action work) in _queue.GetConsumingEnumerable())
            {
                work();
                TokenImpersonationLevel level = WindowsIdentity.GetCurrent().ImpersonationLevel;
                Console.WriteLine($"   {name} finished, thread {Environment.CurrentManagedThreadId}: " +
                    (level == TokenImpersonationLevel.None ? "process identity" : "impersonated identity"));
            }
        });
        _thread.Start();
    }

    public void Run(string name, Action work) => _queue.Add((name, work));

    public void Dispose()
    {
        _queue.CompleteAdding();
        _thread.Join();
    }
}
