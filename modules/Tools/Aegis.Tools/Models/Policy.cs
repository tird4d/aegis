using Aegis.Contracts.Models;

namespace Aegis.Tools.Models;

// One clause of the policy conditions (Versicherungsbedingungen), e.g. "§3 Leitungswasser".
// Peril = which peril this clause covers; null for general clauses (e.g. deductible).
// Today a few fictional clauses; later the same shape can come from the conditions PDF (spec 06, decision D).
public record PolicyClause(string Id, string Title, string Text, PerilType? Peril);

// An insurance policy as the tools need it. No PII: the policy holder is not part of it.
// Owner: module 6, container "policies" (partition key /policyNumber).
public record Policy(
    string PolicyNumber,
    DateOnly ValidFrom,
    DateOnly ValidTo,
    IReadOnlyList<PerilType> CoveredPerils,
    decimal Deductible,          // Selbstbeteiligung, in euro
    decimal SumInsured,          // Versicherungssumme: the most the insurer pays
    IReadOnlyList<PolicyClause> Clauses)
{
    public string Id => PolicyNumber;   // Cosmos needs "id"; one document per policy
    public string Type => "policy";
}
