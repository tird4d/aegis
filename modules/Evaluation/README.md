# Module 10 · Evaluation

Measures how well every step works, and documents every change with its result. Spec: `aegis-docs/specs/11-evaluation.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Evaluation` | **Logic**, pure C#: cases, comparisons, runs, before/after, report | Contracts only | Aegis.Eval, the page `/evaluation` in Aegis.Review.Web |
| `Aegis.Evaluation.Tests` | xUnit tests with a fake runner; also checks that all case files are valid | Aegis.Evaluation | `dotnet test` |
| `tools/Aegis.Eval` | **Console**: runs the cases with the real handlers, prompts and Azure AI services | the logic libraries; the adapter files of the hosts are compiled in | a developer, locally |

## Data it owns

- `testdata/eval/<group>/*.json`: the cases (input, expected answer, why it is difficult). A new case is a new file, no code.
- `testdata/eval/runs/*.json`: one file for each saved run.
- `testdata/eval/RESULTS.md`: the readable history, **generated** from the runs.

Nothing is written to Cosmos, Blob or a queue: `MemoryWorld` replaces them.

## What is documented for each run

| Question | Field | Filled by |
|---|---|---|
| What was changed, and why? | `change`, `reason` | `--save "..." --why "..."` (both required) |
| Which exact code, prompts and model? | `commit`, `prompts` (full text), `model` | the tool; it refuses to save uncommitted code |
| What came out? | `cases`: every try with expected and actual | the tool |
| Better or worse than before? | table, better/worse lists and prompt diff in `RESULTS.md` | the tool |
| What do we learn from it, and do we keep it? | `conclusion`, `kept` | `--conclude "..." --keep yes` or `no` |

## How to use it

```bash
az login
export AiEndpoint="$(cd infra && terraform output -raw ai_endpoint)"

dotnet run --project tools/Aegis.Eval -- --list                    # show the cases, no model call
dotnet run --project tools/Aegis.Eval -- --only facts-02           # try one case
# 1. change ONE thing (a prompt or a rule)   2. commit   3. measure and save   4. write the conclusion
dotnet run --project tools/Aegis.Eval -- --save "Kürzerer Prompt" --why "facts-02 nahm den Nettobetrag"
dotnet run --project tools/Aegis.Eval -- --conclude "Hilft, kein Fall wurde schlechter." --keep yes
```

A change that does not help is reverted with git; its run stays in the history. `--holdout` belongs only to the first and the last run.
