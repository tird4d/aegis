using Aegis.Tools.Rules;
using Aegis.Tools.Tools;

namespace Aegis.Tools;

// The one list of all tools and risk rules. A new tool or rule = one line here.
// Plain C# (no DI package), so the logic library still references only Contracts.
public static class ToolCatalog
{
    public static IReadOnlyList<IRiskRule> RiskRules() =>
    [
        new IncidentSoonAfterPolicyStart(),
        new InvoiceDateBeforeIncident(),
        new SameFileInOtherClaim(),
        new PossibleDuplicateInvoice(),
        new UnverifiedOrUnclassified(),
    ];

    public static IReadOnlyList<IClaimTool> Tools() =>
    [
        new GetPolicy(),
        new CheckCoverage(),
        new CalculatePayout(),
        new ListMissingDocuments(),
        new CheckRiskSignals(RiskRules()),
    ];
}
