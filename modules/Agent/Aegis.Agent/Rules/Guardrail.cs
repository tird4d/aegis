using Aegis.Contracts.Models;
using Aegis.Tools.Models;
using Aegis.Tools.Tools;

namespace Aegis.Agent.Rules;

// One check of the model's answer against the deterministic tool results (5.3).
// Returns a violation code, or null if the answer is fine. A new check = one new class + one line in All.
public interface IGuardrailRule
{
    string? Check(AgentResult result, IReadOnlyDictionary<string, ToolResult> tools);
}

// The model may never be MORE generous than the tools. If it says Approve while a tool says no,
// the final recommendation becomes ReferToExpert and the violation is stored for the human (5.3, 5.4).
// The guardrail uses tool results computed in C# for every tool, not only the ones the model called:
// a model that skips CheckCoverage cannot get around it.
public static class Guardrail
{
    public static IReadOnlyList<IGuardrailRule> All() =>
    [
        new ApproveNeeds(nameof(CheckCoverage), CheckCoverage.Covered, "ApproveButNotCovered"),
        new ApproveNeeds(nameof(ListMissingDocuments), ListMissingDocuments.Complete, "ApproveButDocumentsMissing"),
        new ApproveNeeds(nameof(CheckRiskSignals), CheckRiskSignals.NoSignals, "ApproveDespiteRiskSignals"),
        new ApproveNeeds(nameof(CalculatePayout), CalculatePayout.Calculated, "ApproveButNothingToPay"),
    ];

    public static (Recommendation Final, IReadOnlyList<string> Violations) Apply(
        AgentResult result, IReadOnlyDictionary<string, ToolResult> tools, IEnumerable<IGuardrailRule> rules)
    {
        var violations = rules.Select(r => r.Check(result, tools)).OfType<string>().ToList();
        return (violations.Count == 0 ? result.Recommendation : Recommendation.ReferToExpert, violations);
    }
}

// "Approve only if tool X said Y."
public class ApproveNeeds(string tool, string verdict, string violation) : IGuardrailRule
{
    public string? Check(AgentResult result, IReadOnlyDictionary<string, ToolResult> tools) =>
        result.Recommendation == Recommendation.Approve && tools[tool].Verdict != verdict ? violation : null;
}
