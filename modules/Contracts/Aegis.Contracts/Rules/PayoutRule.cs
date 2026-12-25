namespace Aegis.Contracts.Rules;

// The payout formula (6.5): invoices − deductible, at least 0, at most the sum insured.
// Shared on purpose (spec 10, decision E): the tool CalculatePayout uses it for the agent, and the
// review panel uses it again when the human leaves an invoice out. One formula, not two.
public static class PayoutRule
{
    public static decimal Calculate(decimal invoiceTotal, decimal deductible, decimal sumInsured) =>
        Math.Clamp(invoiceTotal - deductible, 0, sumInsured);
}
