# Behavioral Protection: Judging Applications by What They Do, Not What They Are

Code for [Behavioral Protection: Judging Applications by What They Do, Not What They Are](https://bytesavant.net/articles/behavioral-protection), published October 17, 2024.

The article's code blocks, compiled as a project. Each file holds one code block exactly as published. This is design-level code for an endpoint agent: it compiles, but it is not a complete program.

| File | What it is |
|---|---|
| `BehavioralProtection/BehaviorPipeline.cs` | The bounded event channel and the background service that scores events and passes verdicts to the responders. |
| `BehavioralProtection/BehaviorScorer.cs` | The event model and the per-process score: severity, decay over time, and a bonus for activity across categories. |
| `BehavioralProtection.Tests/BehaviorScorerTests.cs` | Scoring tests with a fake clock. |

## Build and test

```bash
dotnet build BehavioralProtection
dotnet test BehavioralProtection.Tests
```

Targets .NET 8. The tests need the .NET 8 runtime.
