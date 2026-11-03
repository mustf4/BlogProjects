# The Handle You Never Meant to Share: Hidden Security Risks in Windows Process Creation

Code for [The Handle You Never Meant to Share: Hidden Security Risks in Windows Process Creation](https://bytesavant.net/articles/handle-inheritance-process-creation), published November 13, 2025.

A demo that starts child processes in different ways and shows which of the parent's handles they can use.

| File | What it is |
|---|---|
| `HandleDemo/Program.cs` | Opens a file, starts a child with `Process.Start` and with `SafeProcessLauncher`, and shows whether the child can read the file through the inherited handle. |
| `HandleDemo/Native.cs` | The Windows API declarations, clearing handle inheritance, and the kill-on-close job object. |
| `HandleDemo/SafeProcessLauncher.cs` | Starts a child that inherits exactly the handles you list, placed in a job object from creation. |
| `HandleDemo/HandleSharing.cs` | Gives one specific process read-only access to an open file with `DuplicateHandle`, without inheritance. |

## Run

```bash
dotnet run --project HandleDemo
```

Windows only. Creates a file in the temp folder and deletes it.
