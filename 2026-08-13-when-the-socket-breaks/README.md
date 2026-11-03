# When the Socket Breaks: Timeouts, Half-Open Connections, and Resilient Network Communication

Code for [When the Socket Breaks: Timeouts, Half-Open Connections, and Resilient Network Communication](https://bytesavant.net/articles/when-the-socket-breaks), published August 13, 2026.

Failure experiments against a loopback server, and the resilient connection from the article.

| File | What it is |
|---|---|
| `SocketLab/FaultyServer.cs` | A loopback server that can hang, reset, or close its connection on command. |
| `SocketLab/ResilientConnection.cs` | A connect deadline, application heartbeats with write deadlines, and reconnects with capped, jittered backoff. |
| `SocketLab/Program.cs` | Ten failure experiments, each reporting what the client noticed and how fast. |
| `results/socket-results.txt` | The results from the article. |

## Run

```bash
dotnet run -c Release --project SocketLab
```

Takes about 90 seconds: two experiments wait 15 seconds for something that never happens, and one waits for the Windows connect timeout. The unreachable-address experiments connect to 192.0.2.1, an address reserved for documentation.
