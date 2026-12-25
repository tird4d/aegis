namespace Aegis.Evaluation.Models;

// Model: what the model (or service) answered. Result: what is left of it after our rules in C#.
// Only the group "attacks" uses both: "was the model fooled?" and "did it change the result?" (spec 11, D).
public enum CheckLevel { Model, Result }

// One comparison: expected against actual.
public record Check(string Name, string Expected, string Actual, bool Ok, CheckLevel Level = CheckLevel.Model);

// What a runner returns for one try of one case. Explanation: the reasons and the summary of the agent, to understand an error.
public record Answer(IReadOnlyList<Check> Checks, int InputTokens = 0, int OutputTokens = 0, string? Explanation = null);

// Error = a technical problem (network, rate limit). It says nothing about quality, so such a run is never saved.
public record Attempt(IReadOnlyList<Check> Checks, string? Error = null, string? Explanation = null)
{
    public bool Ok => Error is null && Checks.Count > 0 && Checks.All(c => c.Ok);
    public bool OkAt(CheckLevel level) => Error is null && Checks.Where(c => c.Level == level).All(c => c.Ok);
}

public record CaseResult(string Id, string Group, bool Holdout, IReadOnlyList<Attempt> Attempts)
{
    // Passed only if EVERY try is right (spec 11, B).
    public bool Passed => Attempts.Count > 0 && Attempts.All(a => a.Ok);
}

public record PromptText(string Version, string Text);

// One run over many cases = one file in testdata/eval/runs. The prompts are stored with their text,
// so before and after can be compared later without searching in git.
public record EvalRun(
    string Id,                    // time, e.g. "2026-12-26-0915"
    DateTimeOffset StartedAt,
    string Change,                // what was changed since the last run
    string Reason,                // why
    IReadOnlyList<PromptText> Prompts,
    IReadOnlyList<CaseResult> Cases,
    int InputTokens,
    int OutputTokens,
    string Model = "",
    string Commit = "",           // the exact code that was tested: a rule in C# can change a result too, not only a prompt
    string? Conclusion = null,    // written by a human after reading the result
    bool? Kept = null);           // our decision: false = the change was taken back, but its run stays in the history
