namespace Aegis.Contracts.Models;

// What every tool returns (6.6): a verdict, reason codes, and the data the verdict is based on.
// The model reads it to explain; the guardrail checks the verdict; the human sees all of it.
// Verdicts are strings (not one enum) so a new tool can bring its own verdicts.
public record ToolResult(
    string Tool,
    string Verdict,
    IReadOnlyList<string> Reasons,
    IReadOnlyDictionary<string, object?> Inputs);
