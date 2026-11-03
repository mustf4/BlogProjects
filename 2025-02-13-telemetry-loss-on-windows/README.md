# When the Security Agent Goes Blind: Understanding Telemetry Loss on Windows

Code for [When the Security Agent Goes Blind: Understanding Telemetry Loss on Windows](https://bytesavant.net/articles/telemetry-loss-on-windows), published February 13, 2025.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `TelemetryHealth/EtwHealthMonitor.cs` | A background service that checks that the ETW session still exists and reports lost events. |
| `TelemetryHealth/SequenceGapDetector.cs` | Detects gaps in the driver's message sequence numbers, and driver restarts. |
| `TelemetryHealth/FileCanary.cs` | Writes a canary file and reports reduced visibility when the matching event never arrives. |
| `TelemetryHealth/VisibilityTracker.cs` | Combines the signals into Full, Degraded, or Blind, and returns to Full only after a quiet period. |
| `TelemetryHealth/Examples.cs` | The ETW session setup from the article, wrapped in a method. `IEtwConsumer` stands in for the agent's event pipeline. |

## Build

```bash
dotnet build TelemetryHealth
```

Windows only. Uses [Microsoft.Diagnostics.Tracing.TraceEvent](https://www.nuget.org/packages/Microsoft.Diagnostics.Tracing.TraceEvent).
