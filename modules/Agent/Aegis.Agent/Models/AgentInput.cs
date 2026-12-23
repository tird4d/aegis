using Aegis.Contracts.Models;

namespace Aegis.Agent.Models;

// The only claim data the model gets (3.14): chosen fields from ClaimFacts, never a whole document.
// Not here: the policy number (tools find the policy, 3.15), file names (never tokenized), quotes.
public record AgentInput(
    PerilType Peril,
    DateOnly? IncidentDate,
    string? PostalCode,
    string? Description,                  // tokenized by module 3
    IReadOnlyList<AgentDocument> Documents)
{
    public static AgentInput From(ClaimFacts facts) => new(
        facts.Form.Peril, facts.Form.IncidentDate, facts.Form.PostalCode, facts.Form.Description,
        facts.Documents.Select(AgentDocument.From).ToList());
}

// One document as the model sees it: its type and the verified values, nothing else.
public record AgentDocument(
    DocumentType Type,
    string? Vendor, DateOnly? Date, decimal? Total, decimal? AdvancePayments,   // invoice / estimate
    string? Item, decimal? Price,                                               // receipt
    DateOnly? IncidentDate,                                                     // police report
    IReadOnlyList<string> UnverifiedFields)
{
    public static AgentDocument From(FileExtraction d) => new(
        d.DocumentType,
        d.Invoice?.Vendor?.Value, d.Invoice?.Date?.Value ?? d.Receipt?.PurchaseDate?.Value,
        d.Invoice?.Total?.Value, d.Invoice?.AdvancePayments?.Value,
        d.Receipt?.Item?.Value, d.Receipt?.Price?.Value,
        d.PoliceReport?.IncidentDate?.Value,
        d.Unverified);
}
