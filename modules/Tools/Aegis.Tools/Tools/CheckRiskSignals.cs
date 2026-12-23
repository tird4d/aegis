using Aegis.Contracts.Models;
using Aegis.Tools.Models;
using Aegis.Tools.Rules;

namespace Aegis.Tools.Tools;

// 6.5: runs every registered risk rule. Only signals for the human, never a fraud verdict.
public class CheckRiskSignals(IEnumerable<IRiskRule> rules) : IClaimTool
{
    public const string NoSignals = "NoSignals";
    public const string Signals = "Signals";

    public string Name => "CheckRiskSignals";
    public string Description => "Checks risk signals for the human reviewer (e.g. invoice dated before the incident). Signals are hints, never a fraud verdict.";

    public ToolResult Run(ClaimContext context)
    {
        var found = rules.Select(r => r.Check(context)).OfType<RiskSignal>().ToList();

        return new(Name, found.Count == 0 ? NoSignals : Signals,
            found.Select(s => s.Code).ToList(),
            found.ToDictionary(s => s.Code, s => (object?)s.Inputs));
    }
}
