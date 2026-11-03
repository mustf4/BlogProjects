# Your AI Doesn't Know Your Codebase: Engineering Context for Large Software Projects

Code for [Your AI Doesn't Know Your Codebase: Engineering Context for Large Software Projects](https://bytesavant.net/articles/engineering-context-for-ai-coding-agents), published December 11, 2025.

The solution map generator, the architecture tests, and the Contoso Inventory sample they run against.

| File | What it is |
|---|---|
| `SolutionMap/Program.cs` | Generates a project map from a .sln or .slnx: projects, references, blast radius, and packages. |
| `ArchitectureTests/ArchitectureTests.cs` | The dependency rules from `sample/docs/architecture.md` as a test, checked against the sample's compiled assemblies. |
| `sample/AGENTS.md, sample/CLAUDE.md` | The agent instructions from the article. |
| `sample/docs/ai/solution-map.md` | The map that SolutionMap generates for the sample. |
| `sample/docs/architecture.md` | The dependency rules that ArchitectureTests enforces. |
| `sample/src, sample/tests` | The seven projects of the sample solution. |

The article shows the sample's project files and agent instructions. The C# code in `sample/` and `sample/docs/architecture.md` are not from the article: they are the minimum that makes the solution build and its tests pass, so that ArchitectureTests has real assemblies to inspect. AGENTS.md mentions folders that this minimal sample does not have, such as `Infrastructure/Resilience` and `eng/`.

## Run

```bash
dotnet run --project SolutionMap -- sample/Contoso.Inventory.slnx sample/docs/ai/solution-map.md
dotnet test ArchitectureTests
dotnet test sample/Contoso.Inventory.slnx
```

The generated table and blast radius match the article. The package list also includes the test SDK and runner, which the sample's test projects reference so that their tests run.
