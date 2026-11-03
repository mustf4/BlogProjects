# The Race Between Detection and Execution: Why Timing Matters in Endpoint Security

Code for [The Race Between Detection and Execution: Why Timing Matters in Endpoint Security](https://bytesavant.net/articles/detection-vs-execution-timing), published July 17, 2025.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `VerdictTiming/VerdictCoordinator.cs` | Gives each scan a time budget, falls back to the declared failure mode, runs one scan for many requests for the same file, and remediates files that were allowed while their scan was pending. |

`FailureMode` comes from [Fail Open or Fail Closed?](../2025-05-15-fail-open-or-fail-closed), which this project references.

## Build

```bash
dotnet build VerdictTiming
```

Windows only.
