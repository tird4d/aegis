using Aegis.Contracts.Models;
using Aegis.Contracts.Rules;
using Aegis.Tools.Models;

namespace Aegis.Tools.Tools;

// 6.5: payout = verified invoice totals − deductible, at least 0, at most the sum insured.
// Estimates are shown apart (not paid before the work is done). The LLM never calculates money (6.1).
public class CalculatePayout : IClaimTool
{
    public const string Calculated = "Calculated";
    public const string NothingToPay = "NothingToPay";
    public const string Unknown = "Unknown";

    public string Name => "CalculatePayout";
    public string Description => "Calculates the possible payout from the verified invoices, the deductible and the sum insured.";

    public ToolResult Run(ClaimContext context)
    {
        var facts = context.Facts;
        var invoices = facts.Documents.Where(d => d.DocumentType == DocumentType.Invoice).ToList();
        var advancePayments = invoices.Sum(d => d.Invoice?.AdvancePayments?.Value ?? 0);
        var inputs = new Dictionary<string, object?>
        {
            ["invoiceTotal"] = facts.InvoiceTotal,
            ["estimateTotal"] = facts.EstimateTotal,
            ["advancePayments"] = advancePayments,
        };

        if (context.Policy is not { } policy)
            return new(Name, Unknown, [GetPolicy.NotFound], inputs);
        if (facts.InvoiceTotal <= 0)
            return new(Name, Unknown, ["NoVerifiedInvoiceTotal"], inputs);

        var payout = PayoutRule.Calculate(facts.InvoiceTotal, policy.Deductible, policy.SumInsured);
        inputs["deductible"] = policy.Deductible;
        inputs["sumInsured"] = policy.SumInsured;
        inputs["payout"] = payout;

        var reasons = new List<string>();
        if (payout == 0) reasons.Add("BelowDeductible");
        if (payout == policy.SumInsured) reasons.Add("CappedAtSumInsured");
        // Invoice totals are the amounts as written (4.16); paid advances are only reported, the human decides.
        if (advancePayments > 0) reasons.Add("AdvancePaymentsNotIncluded");

        return new(Name, payout == 0 ? NothingToPay : Calculated, reasons, inputs);
    }
}
