using Aegis.Contracts.Models;

namespace Aegis.Privacy.Models;

// The claim form without personal data, one per claim in "contexts" (id = "form", 3.11).
// Only chosen fields; name, street, email and phone are not copied (3.8).
public record FormContext(
    Guid ClaimId,
    string PolicyNumber,       // a field for the tools, never in a prompt (3.14, 3.15)
    PerilType Peril,
    DateOnly? IncidentDate,
    string? Description,       // tokenized, same tokens as in the files
    string? PostalCode,        // postal code and city stay (3.8)
    string? City)
{
    public string Id => "form";
    public string Type => "form";
}
