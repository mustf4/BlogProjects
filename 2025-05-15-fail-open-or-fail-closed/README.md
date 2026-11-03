# Fail Open or Fail Closed? What Happens When Endpoint Protection Stops Working

Code for [Fail Open or Fail Closed? What Happens When Endpoint Protection Stops Working](https://bytesavant.net/articles/fail-open-or-fail-closed), published May 15, 2025.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `FailurePolicy/FailurePolicyGate.cs` | Each decision declares how it behaves when its component is unavailable. Undeclared decisions fail closed, and every fallback is audited. |
| `FailurePolicy/VerdictWorker.cs` | Runs the verdict loop and exits with an error code when it fails, so that the Service Control Manager's recovery actions apply. |
| `FailurePolicy/LoopWatchdog.cs` | Tells an idle loop from a stuck one, through a heartbeat on every iteration. |
| `FailurePolicy/CrashLoopGuard.cs` | Counts recent starts and switches to safe mode when the service keeps crashing. |
| `FailurePolicy/ArticleContext.cs` | `IVerdictLoop`, the loop the worker runs. Not article code. |

## Build

```bash
dotnet build FailurePolicy
```

Windows only. [The Race Between Detection and Execution](../2025-07-17-detection-vs-execution-timing) builds on this project's failure modes.
