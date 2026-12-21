namespace Aegis.Contracts.Models;

// One document per file in the Cosmos container "documents" (2.2). Owner: module 2.
// Published in Contracts so other modules can read it through IReadResults (D.9).
// Only metadata: the text itself (still with raw PII) is in Blob at ReadPath.
public record DocumentRecord(
    string Id,             // = fileId, so a second read of the same file finds it (2.7)
    Guid ClaimId,          // partition key /claimId
    string FileName,       // original name, for the UI
    string SourcePath,     // claims/{claimId}/{fileId}.pdf (original, module 1)
    string? ReadPath,      // claims-read/{claimId}/{fileId}.md; null if Unreadable
    int Pages,
    ReadOutcome Outcome,
    string? Reason,        // only for Unreadable
    DateTimeOffset ReadAt)
{
    // Every stored document says what it is (spec 03, I.12).
    public string Type => "document";
}
