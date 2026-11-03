# When SYSTEM Becomes Someone Else: The Security Risks of Windows Token Impersonation

Code for [When SYSTEM Becomes Someone Else: The Security Risks of Windows Token Impersonation](https://bytesavant.net/articles/windows-token-impersonation-risks), published February 12, 2026.

Experiments that show where impersonation leaks or gets lost in async .NET code.

| File | What it is |
|---|---|
| `ImpersonationDemo/Program.cs` | Four experiments: raw impersonation across an await, a worker thread that forgot to revert, `RunImpersonatedAsync`, and the synchronous overload with an async lambda. |
| `ImpersonationDemo/PipeExamples.cs` | Unsafe and safe ways for a pipe server to open a file that a client names: with the service's rights, or as the client. |

## Run

```bash
dotnet run --project ImpersonationDemo
```

Windows only. The demo impersonates a copy of your own token, so it needs no privileges and changes nothing.
