# Who Really Blocked That Connection? Tracing a Decision Through the Windows Filtering Platform

Code for [Who Really Blocked That Connection? Tracing a Decision Through the Windows Filtering Platform](https://bytesavant.net/articles/who-blocked-that-connection) (draft, planned for December 10, 2026).

WfpLab, a command-line tool that reads the Windows Filtering Platform's policy and its audit trail, and
measures how WFP arbitrates between filters.

| File | What it is |
|---|---|
| `WfpLab/Native.cs` | P/Invoke declarations for the WFP management API, from the Windows SDK headers. |
| `WfpLab/WfpEngine.cs` | A session with the Base Filtering Engine: enumerate and look up filters, sublayers, providers, layers, callouts; add sublayers and filters. |
| `WfpLab/AuditLog.cs` | Reads events 5157 and 5152 from the Security log. |
| `WfpLab/Commands.cs` | `summary`, `filter` and `blocked`. |
| `WfpLab/Arbitration.cs` | Seven arbitration scenarios, each with temporary filters that match only WfpLab's own connection. |
| `WfpLab/Program.cs` | Command-line entry point. |
| `run-arbitration.ps1` | Added to run the experiment: turns failure auditing on, runs it, restores the setting. |
| `results/testvm-inventory.txt` | `summary`, `filter` and `blocked` on a clean Windows 11 virtual machine. |
| `results/arbitration.txt` | The arbitration results, once `run-arbitration.ps1` has been run. |

## Run

Every command needs an elevated prompt.

```bash
dotnet run -c Release --project WfpLab -- summary connect-v4
dotnet run -c Release --project WfpLab -- blocked 30
```

The arbitration experiment adds filters, so run it on a test machine:

```powershell
dotnet publish WfpLab -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o .
.\run-arbitration.ps1
```
