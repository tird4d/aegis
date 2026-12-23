
namespace Aegis.Contracts.Models;

// The form facts the agent needs (4.9). Name, street, email and phone were never here (module 3);
// the policy number is left out too: tools find it by claimId (3.15).
public record FormFacts(PerilType Peril, DateOnly? IncidentDate, string? PostalCode, string? Description);

// Everything module 4 knows about a claim, in one document (4.2, step 3). Built in C#, no LLM.
// One per claim in "extractions" (id = "facts"). This is the input of module 5.
// Published in Contracts (with the records it contains) so module 5 can read it through IExtractionResults (D.9).
public record ClaimFacts(
    Guid ClaimId,
    FormFacts Form,
    IReadOnlyList<FileExtraction> Documents,   // one per file, photos included
    decimal InvoiceTotal,                      // sum of the verified invoice totals
    decimal EstimateTotal,                     // estimates are kept apart (6.5)
    DateTimeOffset BuiltAt)
{
    public string Id => "facts";
    public string Type => "facts";
}
