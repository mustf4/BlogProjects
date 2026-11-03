# Your Local Database Is Part of Your Attack Surface: Securing SQLite in Endpoint Agents

Code for [Your Local Database Is Part of Your Attack Surface: Securing SQLite in Endpoint Agents](https://bytesavant.net/articles/securing-sqlite-in-endpoint-agents), published June 12, 2025.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `SecureLocalDatabase/ProtectedFolder.cs` | Creates the data folder for SYSTEM and Administrators only, and checks that nobody else can write to it. |
| `SecureLocalDatabase/PolicyStore.cs` | Returns the stored policy only while the server's signature over it still verifies. |
| `SecureLocalDatabase/LocalIntegrityKey.cs` | A machine-local key, protected with DPAPI under the service account. |
| `SecureLocalDatabase/LocalDatabase.cs` | Opens the database and runs SQLite's integrity check before using it. |
| `SecureLocalDatabase/VerdictCache.cs` | Cached verdicts with an HMAC on every row. Rows that fail the check are ignored and reported. |

## Build

```bash
dotnet build SecureLocalDatabase
```

Windows only.
