# The Model Was Right in the Demo: Measuring an LLM Classifier Before You Trust It

Code for [The Model Was Right in the Demo: Measuring an LLM Classifier Before You Trust It](https://bytesavant.net/articles/measuring-an-llm-classifier) (draft, planned for February 11, 2027).

ClassifierEval measures a command-line classifier (a regular-expression baseline or a Claude model) on a
labeled set: recall, precision, and accuracy with 95% Wilson intervals, run-to-run consistency, refusals,
latency, and tokens, plus a regression gate for CI.

| File | What it is |
|---|---|
| `data/make-dataset.ps1` | Generates the 40 labeled command lines; every address and URL is non-functional. |
| `data/commands.jsonl` | The labeled set: 20 suspicious (plain, evasive), 20 benign (ordinary, look-alike). |
| `ClassifierEval/Classifiers.cs` | The rules baseline and the Claude classifier (structured output, refusals recorded). |
| `ClassifierEval/Metrics.cs` | Wilson intervals, percentiles, and the confusion matrix. |
| `ClassifierEval/Program.cs` | `run` and `compare`. |
| `results/rules.txt`, `results/rules.json` | The baseline run from the article. |

## Run

```bash
dotnet run -c Release --project ClassifierEval -- run data/commands.jsonl rules 5 results/rules.json
```

The Claude run needs `ANTHROPIC_API_KEY` (or an `ant auth login` profile) and costs money: 40 items x 5 repeats
is 200 requests.

```bash
dotnet run -c Release --project ClassifierEval -- run data/commands.jsonl claude-opus-5-5 5 results/claude-opus-5-5.json
dotnet run -c Release --project ClassifierEval -- compare results/rules.json results/claude-opus-5-5.json
```
