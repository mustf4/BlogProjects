# BlogProjects

Code from the articles on [ByteSavant](https://bytesavant.net), one folder per article.

Each folder holds the article's code as buildable projects, a README that maps the files to the article, and the raw results for articles with measurements. Source files match the code in the articles. Anything added only to make the code compile or run is named as such in the folder's README.

## Articles

| Published | Article | Folder |
|---|---|---|
| 2024-10-17 | [Behavioral Protection](https://bytesavant.net/articles/behavioral-protection) | [behavioral-protection](2024-10-17-behavioral-protection) |
| 2024-11-14 | [Three Levels Up](https://bytesavant.net/articles/parent-process-chain) | [parent-process-chain](2024-11-14-parent-process-chain) |
| 2024-12-12 | [The PID Is Not the Process](https://bytesavant.net/articles/pid-is-not-the-process) | [pid-is-not-the-process](2024-12-12-pid-is-not-the-process) |
| 2025-01-16 | [The Update That Compromised the Defender](https://bytesavant.net/articles/securing-endpoint-agent-updates) | [securing-endpoint-agent-updates](2025-01-16-securing-endpoint-agent-updates) |
| 2025-02-13 | [When the Security Agent Goes Blind](https://bytesavant.net/articles/telemetry-loss-on-windows) | [telemetry-loss-on-windows](2025-02-13-telemetry-loss-on-windows) |
| 2025-03-13 | [PowerShell Is Not Malware](https://bytesavant.net/articles/powershell-is-not-malware) | [powershell-is-not-malware](2025-03-13-powershell-is-not-malware) |
| 2025-04-17 | [A Valid Digital Signature Does Not Mean an Application Is Safe](https://bytesavant.net/articles/valid-signature-is-not-safety) | [valid-signature-is-not-safety](2025-04-17-valid-signature-is-not-safety) |
| 2025-05-15 | [Fail Open or Fail Closed?](https://bytesavant.net/articles/fail-open-or-fail-closed) | [fail-open-or-fail-closed](2025-05-15-fail-open-or-fail-closed) |
| 2025-06-12 | [Your Local Database Is Part of Your Attack Surface](https://bytesavant.net/articles/securing-sqlite-in-endpoint-agents) | [securing-sqlite-in-endpoint-agents](2025-06-12-securing-sqlite-in-endpoint-agents) |
| 2025-07-17 | [The Race Between Detection and Execution](https://bytesavant.net/articles/detection-vs-execution-timing) | [detection-vs-execution-timing](2025-07-17-detection-vs-execution-timing) |
| 2025-08-14 | [When AI Agents Execute Commands](https://bytesavant.net/articles/ai-agents-execute-commands) | [ai-agents-execute-commands](2025-08-14-ai-agents-execute-commands) |
| 2025-09-11 | [Security Without the Internet](https://bytesavant.net/articles/endpoint-protection-offline) | [endpoint-protection-offline](2025-09-11-endpoint-protection-offline) |
| 2025-10-16 | [The Memory Leak That Isn't](https://bytesavant.net/articles/hidden-memory-growth-dotnet) | [hidden-memory-growth-dotnet](2025-10-16-hidden-memory-growth-dotnet) |
| 2025-11-13 | [The Handle You Never Meant to Share](https://bytesavant.net/articles/handle-inheritance-process-creation) | [handle-inheritance-process-creation](2025-11-13-handle-inheritance-process-creation) |
| 2025-12-11 | [Your AI Doesn't Know Your Codebase](https://bytesavant.net/articles/engineering-context-for-ai-coding-agents) | [engineering-context-for-ai-coding-agents](2025-12-11-engineering-context-for-ai-coding-agents) |
| 2026-01-15 | [Death by a Thousand Writes](https://bytesavant.net/articles/hidden-disk-io-bottlenecks-dotnet) | [hidden-disk-io-bottlenecks-dotnet](2026-01-15-hidden-disk-io-bottlenecks-dotnet) |
| 2026-02-12 | [When SYSTEM Becomes Someone Else](https://bytesavant.net/articles/windows-token-impersonation-risks) | [windows-token-impersonation-risks](2026-02-12-windows-token-impersonation-risks) |
| 2026-03-12 | [When AI Refactors 200 Files](https://bytesavant.net/articles/verifying-large-ai-refactors) | [verifying-large-ai-refactors](2026-03-12-verifying-large-ai-refactors) |
| 2026-04-16 | [When the Queue Becomes the Bottleneck](https://bytesavant.net/articles/queue-backpressure-fair-scheduling) | [queue-backpressure-fair-scheduling](2026-04-16-queue-backpressure-fair-scheduling) |
| 2026-05-14 | [The DLL That Wasn't Supposed to Load](https://bytesavant.net/articles/unintended-dll-loading-windows) | [unintended-dll-loading-windows](2026-05-14-unintended-dll-loading-windows) |
| 2026-06-11 | [From Crash Dump to Root Cause](https://bytesavant.net/articles/ai-assisted-crash-dump-workflow) | [ai-assisted-crash-dump-workflow](2026-06-11-ai-assisted-crash-dump-workflow) |
| 2026-07-16 | [When DNS Lies](https://bytesavant.net/articles/when-dns-lies) | [when-dns-lies](2026-07-16-when-dns-lies) |
| 2026-08-13 | [When the Socket Breaks](https://bytesavant.net/articles/when-the-socket-breaks) | [when-the-socket-breaks](2026-08-13-when-the-socket-breaks) |

Most articles from October 2024 to September 2025 show design-level code for endpoint security agents: it compiles and, where the article includes tests, passes them, but it is not a complete product. Articles from October 2025 on come with complete programs you can run, and where an article reports measurements, its folder includes the raw results.

## Build

```bash
dotnet build BlogProjects.slnx
dotnet test BlogProjects.slnx
```

You need Windows and the .NET 10 SDK. Each project targets the .NET version that was available when its article was published, so running all tests also needs the .NET 8 and .NET 9 runtimes. Package versions are the ones the articles were written with.

## Conventions

- C# code uses explicit types, never `var`. The `.editorconfig` reports `var` as a warning.
- Projects that depend on another article's code reference that article's project instead of copying it.
