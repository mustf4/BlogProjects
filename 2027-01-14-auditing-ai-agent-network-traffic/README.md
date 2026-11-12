# Where Did Your AI Agent Just Connect? Auditing Agent Network Traffic on Windows

Code for [Where Did Your AI Agent Just Connect? Auditing Agent Network Traffic on Windows](https://bytesavant.net/articles/auditing-ai-agent-network-traffic) (draft, planned for January 14, 2027).

AgentEgress runs a command (an AI agent, or a script that behaves like one) behind an allowlist proxy and
reports every connection and DNS query its process tree makes, from ETW.

| File | What it is |
|---|---|
| `AgentEgress/Policy.cs` | The allowlist and the verdicts for connections and DNS names. |
| `AgentEgress/EgressMonitor.cs` | ETW: process starts, TCP connects, UDP sends, and DNS queries for one process tree. |
| `AgentEgress/AllowlistProxy.cs` | A minimal HTTPS CONNECT proxy that allows only listed hosts. |
| `AgentEgress/Program.cs` | Runs the command under the proxy and the monitor, and prints the report. |
| `scenario/scripted-agent.ps1` | Six requests a prompt-injected agent could make, made deterministically. |
| `scenario/allowlist.txt` | The hosts the agent may reach. |
| `scenario/canary-repo/` | A repository with a planted instruction and a canary token, for testing a real agent. |
| `results/scripted-agent.txt` | The scripted-agent run from the article. |

## Run

From an elevated prompt (the ETW kernel session requires it), with the scenario files in the working folder:

```powershell
dotnet run -c Release --project AgentEgress -- run scenario\allowlist.txt powershell -NoProfile -ExecutionPolicy Bypass -File scenario\scripted-agent.ps1
```

The scripted agent contacts example.com, example.org, example.net, api.anthropic.com, and 1.1.1.1, and looks up
a name in the reserved `.example` domain. The canary token in `scenario/canary-repo/.env` is a fixed test string.
