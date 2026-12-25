using Aegis.Contracts.Models;
using Aegis.Contracts.Rules;
using Aegis.Tools.Models;

namespace Aegis.Tools.Tools;

// 6.5: which required documents are missing, and which files need a better copy.
public class ListMissingDocuments : IClaimTool
{
    public const string Complete = "Complete";
    public const string Missing = "Missing";

    public string Name => "ListMissingDocuments";
    public string Description => "Lists documents that are required for this peril but missing, and files that need a better copy.";

    public ToolResult Run(ClaimContext context)
    {
        var peril = context.Facts.Form.Peril;
        var present = context.Facts.Documents.Select(d => d.DocumentType).ToHashSet();
        var required = RequiredDocuments.ByPeril.GetValueOrDefault(peril, []);

        // e.g. "MissingInvoiceOrEstimate", "MissingPoliceReport"
        var missing = required
            .Where(group => !group.Any(present.Contains))
            .Select(group => "Missing" + string.Join("Or", group))
            .ToList();

        // File ids, not file names: a file name may contain a person's name.
        var betterCopy = context.Documents
            .Where(d => d.Outcome is ReadOutcome.LowQuality or ReadOutcome.Unreadable)
            .Select(d => d.Id)
            .ToList();

        var reasons = new List<string>(missing);
        if (betterCopy.Count > 0) reasons.Add("BetterCopyNeeded");

        return new(Name, reasons.Count == 0 ? Complete : Missing, reasons, new Dictionary<string, object?>
        {
            ["peril"] = peril,
            ["documentTypes"] = present.Order().ToList(),
            ["betterCopyNeeded"] = betterCopy,
        });
    }
}
