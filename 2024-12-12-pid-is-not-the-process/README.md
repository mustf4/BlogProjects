# The PID Is Not the Process: The Hidden Risks of Process Identity on Windows

Code for [The PID Is Not the Process: The Hidden Risks of Process Identity on Windows](https://bytesavant.net/articles/pid-is-not-the-process), published December 12, 2024.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `ProcessIdentity/ProcessIdentity.cs` | Opens a process once, checks its creation time against the event that named it, and then acts only through that handle. |
| `ProcessIdentity/PipeClientIdentity.cs` | Identifies a named pipe client, and rejects a process created after the connection, whose ID was reused. |
| `ProcessIdentity/Examples.cs` | The short examples: terminating by ID (the race), terminating through a verified identity, and `IsInsideFolder`. `Alert` and `IsSuspicious` are stand-ins, not article code. |

## Build

```bash
dotnet build ProcessIdentity
```

Windows only.
