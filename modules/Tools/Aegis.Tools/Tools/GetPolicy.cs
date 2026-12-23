using Aegis.Contracts.Models;
using Aegis.Tools.Models;

namespace Aegis.Tools.Tools;

public class GetPolicy : IClaimTool
{
    public const string Found = "PolicyFound";
    public const string NotFound = "PolicyNotFound";

    public string Name => "GetPolicy";
    public string Description => "Returns the insurance policy of this claim: validity, covered perils, deductible, sum insured.";

    public ToolResult Run(ClaimContext context)
    {
        if (context.Policy is not { } policy)
            return new(Name, NotFound, [NotFound], new Dictionary<string, object?> { ["policyNumber"] = context.PolicyNumber });

        return new(Name, Found, [Found], new Dictionary<string, object?>
        {
            ["policyNumber"] = policy.PolicyNumber,
            ["validFrom"] = policy.ValidFrom,
            ["validTo"] = policy.ValidTo,
            ["coveredPerils"] = policy.CoveredPerils,
            ["deductible"] = policy.Deductible,
            ["sumInsured"] = policy.SumInsured,
        });
    }
}
