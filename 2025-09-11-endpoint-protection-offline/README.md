# Security Without the Internet: How Endpoint Protection Should Work Offline

Code for [Security Without the Internet: How Endpoint Protection Should Work Offline](https://bytesavant.net/articles/endpoint-protection-offline), published September 11, 2025.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `OfflineProtection/PolicyBundleValidator.cs` | Validates signed policy bundles. They only move forward, and become Stale and then Expired by the trusted clock. |
| `OfflineProtection/TrustedClock.cs` | A time floor that a local clock change cannot move backwards. |
| `OfflineProtection/OfflineGrantVerifier.cs` | Verifies signed offline grants, bound to one device and one action, against the revocation list. |
| `OfflineProtection/OfflineCertificateValidation.cs` | Certificate chain validation against the agent's own root, with cached revocation data and the trusted time. |
| `OfflineProtection/ReconnectionRecovery.cs` | The order of the catch-up steps after the device reconnects. |
| `OfflineProtection/ArticleContext.cs` | The interfaces that `ReconnectionRecovery` calls. Not article code. |

## Build

```bash
dotnet build OfflineProtection
```

Windows only.
