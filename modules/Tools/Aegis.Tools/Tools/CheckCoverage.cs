using Aegis.Contracts.Models;
using Aegis.Tools.Models;

namespace Aegis.Tools.Tools;

// 6.5: covered = incident date inside the policy period AND peril in the covered perils.
public class CheckCoverage : IClaimTool
{
    public const string Covered = "Covered";
    public const string NotCovered = "NotCovered";
    public const string Unknown = "Unknown";

    public string Name => "CheckCoverage";
    public string Description => "Checks whether the policy covers this claim (incident date in the policy period, peril covered) and names the policy clause.";

    public ToolResult Run(ClaimContext context)
    {
        var form = context.Facts.Form;
        var inputs = new Dictionary<string, object?> { ["incidentDate"] = form.IncidentDate, ["peril"] = form.Peril };

        if (context.Policy is not { } policy)
            return new(Name, Unknown, [GetPolicy.NotFound], inputs);
        if (form.IncidentDate is not { } date)
            return new(Name, Unknown, ["IncidentDateMissing"], inputs);

        inputs["validFrom"] = policy.ValidFrom;
        inputs["validTo"] = policy.ValidTo;
        inputs["coveredPerils"] = policy.CoveredPerils;

        var inPeriod = date >= policy.ValidFrom && date <= policy.ValidTo;
        var perilCovered = policy.CoveredPerils.Contains(form.Peril);

        // The clause the verdict is based on, so the human can read it (spec 06, decision D).
        var clause = policy.Clauses.FirstOrDefault(c => c.Peril == form.Peril);
        inputs["clause"] = clause is null ? null : $"{clause.Id} {clause.Title}: {clause.Text}";

        var reasons = new List<string>
        {
            inPeriod ? "IncidentDateWithinPolicyPeriod" : "IncidentDateOutsidePolicyPeriod",
            perilCovered ? "PerilCovered" : "PerilNotCovered",
        };
        return new(Name, inPeriod && perilCovered ? Covered : NotCovered, reasons, inputs);
    }
}
