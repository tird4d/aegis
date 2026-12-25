
namespace Aegis.Contracts.Models;

// One tool call during the run: which tool, and what it answered (5.4: every call is recorded).
public record ToolCall(string Tool, ToolResult Result);

// One document per claim in the Cosmos container "agent-runs" (id = "run", 5.4). Owner: module 5.
// Everything the human (module 7) needs to see WHY: the recommendation, the tool calls, the guardrail.
public record AgentRun(
    Guid ClaimId,
    Recommendation Recommendation,             // final, after the guardrail
    Recommendation ModelRecommendation,        // what the model said
    IReadOnlyList<string> Reasons,
    string Summary,
    string LetterDraft,                        // with tokens; real names only in module 7 (7.3)
    IReadOnlyList<ToolCall> ToolCalls,         // what the model asked for, in order
    IReadOnlyList<string> GuardrailViolations, // empty = the model agreed with the tools
    AgentInput Input,                          // snapshot of what the model saw (D.6), tokens only
    string PromptVersion,
    string Model,
    int InputTokens,
    int OutputTokens,
    DateTimeOffset RanAt,
    IReadOnlyList<ToolResult>? AllResults = null)   // every tool, computed in C# even if the model did not call it (I.24);
                                                    // null in runs from before spec 10
{
    public string Id => "run";
    public string Type => "run";
}
