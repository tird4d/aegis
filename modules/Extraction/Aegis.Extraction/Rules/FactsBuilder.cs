using Aegis.Contracts.Models;
using Aegis.Extraction.Models;

namespace Aegis.Extraction.Rules;

// 4.2 step 3: put the file results together, without an LLM. Simple sums only;
// comparing and judging is the job of the tools in module 6.
public static class FactsBuilder
{
    public static ClaimFacts Build(Guid claimId, FormContext form, IReadOnlyList<FileExtraction> files, DateTimeOffset now)
    {
        var formFacts = new FormFacts(form.Peril, form.IncidentDate, form.PostalCode, form.Description);

        return new ClaimFacts(claimId, formFacts,
            files.OrderBy(f => f.Id).ToList(),
            InvoiceTotal: Sum(files, DocumentType.Invoice),
            EstimateTotal: Sum(files, DocumentType.Estimate),
            now);
    }

    // Unverified totals are null after grounding, so they are not counted.
    private static decimal Sum(IReadOnlyList<FileExtraction> files, DocumentType type) =>
        files.Where(f => f.DocumentType == type).Sum(f => f.Invoice?.Total?.Value ?? 0);
}
