using Aegis.Tools.Models;

namespace Aegis.Tools.Rules;

// One risk signal found by a rule, with the data behind it.
public record RiskSignal(string Code, IReadOnlyDictionary<string, object?> Inputs);

// One risk rule (6.5). Adding a signal = one new class implementing this + one registration line;
// CheckRiskSignals runs every registered rule. A rule only marks, it never says "fraud".
public interface IRiskRule
{
    // null = no signal for this claim.
    RiskSignal? Check(ClaimContext context);
}
