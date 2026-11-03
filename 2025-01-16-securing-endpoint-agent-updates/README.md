# The Update That Compromised the Defender: Securing Endpoint Agent Upgrades

Code for [The Update That Compromised the Defender: Securing Endpoint Agent Upgrades](https://bytesavant.net/articles/securing-endpoint-agent-updates), published January 16, 2025.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `AgentUpdates/ManifestVerifier.cs` | Verifies the signed update manifest before parsing it, and refuses versions older than the highest one ever installed. |
| `AgentUpdates/UpdateStaging.cs` | Writes update files into a folder that only SYSTEM and Administrators can write, never more bytes than the manifest allows, and checks their SHA-256 hashes. |
| `AgentUpdates/DriverProtocol.cs` | Protocol version negotiation, so that the service and the driver can be updated in either order. |
| `AgentUpdates/Examples.cs` | Loading the release public key that ships inside the agent. `ReleaseKeys` is a placeholder; the article describes the key in prose. |

## Build

```bash
dotnet build AgentUpdates
```

Windows only.
