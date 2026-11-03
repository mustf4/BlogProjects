# When AI Refactors 200 Files: How to Verify That It Didn't Break Anything

Code for [When AI Refactors 200 Files: How to Verify That It Didn't Break Anything](https://bytesavant.net/articles/verifying-large-ai-refactors), published March 12, 2026.

The refactoring gates from the article, in a small repository you can try them on.

| File | What it is |
|---|---|
| `sample-repo/scripts/refactor-gates.ps1` | Builds base and head deterministically, compares their public API, and can require byte-identical assemblies for changes declared mechanical. |
| `sample-repo/tools/BenchCompare/Program.cs` | Compares BenchmarkDotNet JSON reports and fails when the head is slower or allocates more. |
| `sample-repo/.github/workflows/refactor-gates.yml` | The CI pipeline: correctness, compatibility, and performance jobs. GitHub runs it only when `sample-repo` is the root of a repository. |
| `sample-repo/src, sample-repo/bench` | `Contoso.Pricing`, the library the gates check, and its benchmark. |
| `scenarios/` | The three changes from the article: `format-only`, `api-change`, and `slower`. |
| `try-scenarios.ps1` | Recreates the three pull requests in a scratch Git repository and runs the gates on each. |

`Contoso.Pricing` and its benchmark are not from the article; they are the small library the article's examples were run on.

## Run

```powershell
./try-scenarios.ps1
./try-scenarios.ps1 -Performance
```

`-Performance` also benchmarks base and head of the `slower` change and compares them with BenchCompare, which adds a few minutes. The script needs PowerShell 7, Git, and the .NET 10 SDK, and restores the `apicompat` tool from NuGet. It works in a temporary folder and deletes it at the end.

Expected results: `format-only` passes with identical assemblies, and `api-change` fails because a public method changed. `slower` passes the compatibility gate, because its API is unchanged; with `-Performance`, the comparison reports it as a regression.
