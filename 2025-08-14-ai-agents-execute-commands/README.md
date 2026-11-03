# When AI Agents Execute Commands: A New Security Boundary on Developer Machines

Code for [When AI Agents Execute Commands: A New Security Boundary on Developer Machines](https://bytesavant.net/articles/ai-agents-execute-commands), published August 14, 2025.

The audit hook and the Claude Code settings from the article.

| File | What it is |
|---|---|
| `AgentAudit/Program.cs` | A Claude Code PreToolUse hook. It appends every command to `%LOCALAPPDATA%\AgentAudit\audit.jsonl` and blocks force pushes. A guard rail against honest mistakes, not a security boundary. |
| `claude-code-settings/permissions.json` | The permission rules example: allowed build and Git commands, denied secrets and network tools. |
| `claude-code-settings/hooks.json` | Registers the hook for every Bash tool call. |

## Build and install

```bash
dotnet publish AgentAudit -c Release -o C:/Tools/AgentAudit
```

Then add the `hooks` section of `claude-code-settings/hooks.json` to a Claude Code settings file. The hook reads the tool call as JSON on standard input; exit code 0 lets the call proceed, and exit code 2 blocks it.
