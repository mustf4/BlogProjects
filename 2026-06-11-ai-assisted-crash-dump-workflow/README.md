# From Crash Dump to Root Cause: Building an AI-Assisted .NET Debugging Workflow

Code for [From Crash Dump to Root Cause: Building an AI-Assisted .NET Debugging Workflow](https://bytesavant.net/articles/ai-assisted-crash-dump-workflow), published June 11, 2026.

A worker that crashes, the evidence collector that turns its dump into a numbered evidence file, and the fix.

| File | What it is |
|---|---|
| `CrashingWorker/Program.cs` | A small worker with the article's bug: an exception escapes an `async void` event handler and terminates the process. |
| `EvidenceCollector/Program.cs` | Runs a fixed set of `dotnet-dump` commands on a dump and writes the results, the log tail, and matching Windows event log entries as numbered evidence. |
| `PriceImporterFix/PriceImporter.cs` | The fixed importer. |
| `PriceImporterFix/PriceImporterTests.cs` | Regression tests that reproduce the crash input. |
| `sample-output/evidence.md` | The evidence file from the article's run. Source paths and the machine name are redacted. |

## Run

```powershell
dotnet tool install --global dotnet-dump
dotnet build CrashingWorker

# Ask the runtime to write a dump when the process crashes
New-Item -ItemType Directory -Force dumps
$env:DOTNET_DbgEnableMiniDump = '1'
$env:DOTNET_DbgMiniDumpType = '2'
$env:DOTNET_DbgMiniDumpName = "$PWD\dumps\%e-%p-%t.dmp"
.\CrashingWorker\bin\Debug\net10.0\CrashingWorker.exe
Remove-Item Env:DOTNET_DbgEnableMiniDump, Env:DOTNET_DbgMiniDumpType, Env:DOTNET_DbgMiniDumpName

$dump = (Get-ChildItem dumps\*.dmp | Select-Object -Last 1).FullName
dotnet run --project EvidenceCollector -- $dump CrashingWorker\bin\Debug\net10.0\worker.log evidence.md

dotnet test PriceImporterFix
```

`EvidenceCollector <dump> <log file> <output .md> [path to dotnet-dump]`. Windows only, because it reads the Windows event log.

A dump contains the process's memory. Keep `dumps/` out of Git and delete it when you are done.
