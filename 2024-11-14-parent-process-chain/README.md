# Three Levels Up: Using the Parent Process Chain to Decide Whether a Program May Run

Code for [Three Levels Up: Using the Parent Process Chain to Decide Whether a Program May Run](https://bytesavant.net/articles/parent-process-chain), published November 14, 2024.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `ParentProcessChain/ProcessTable.cs` | Process identity (ID plus start time) and the table that records each process with its chain of ancestors. |
| `ParentProcessChain/RunningProcessLoader.cs` | Adds the processes that were already running when the service started, through WMI. |
| `ParentProcessChain/ChainPolicy.cs` | Launch rules: which trusted launchers must appear above a program, and within how many levels. |
| `ParentProcessChain/PublisherCache.cs` | Publisher verification with WinVerifyTrust, cached until the file changes. |
| `ParentProcessChain/LaunchGate.cs` | Combines the table, the policy, and the publisher check into a launch decision, within the time the driver waits. |
| `ParentProcessChain/Examples.cs` | The policy example from the article (payroll-export.exe and db-maintenance.exe), wrapped in a method so that it compiles. |
| `ParentProcessChain.Tests/ParentChainTests.cs` | Tests for the chain rules, including a parent whose process ID was reused. |

## Build and test

```bash
dotnet build ParentProcessChain
dotnet test ParentProcessChain.Tests
```

Windows only. [PowerShell Is Not Malware](../2025-03-13-powershell-is-not-malware) builds on this project's process table and launcher rules.
