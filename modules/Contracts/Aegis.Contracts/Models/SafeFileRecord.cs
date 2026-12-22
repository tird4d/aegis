namespace Aegis.Contracts.Models;

// One document per file in the Cosmos container "contexts" (3.11). Owner: module 3.
// Published in Contracts so module 4 can read it through IRedactedResults (D.9).
// The safe text itself is in Blob at SafePath; module 4 reads only this, never the raw text.
public record SafeFileRecord(
    string Id,                       // = fileId, the same id as in module 2
    Guid ClaimId,                    // partition key /claimId
    string FileName,
    string SafePath,                 // claims-safe/{claimId}/{fileId}.md
    IReadOnlyList<string> Tokens,    // tokens in this file, e.g. [PERSON_1]; values only in pii-vault
    string Detector,                 // which layers and model version: if a leak is found later, we know what to redo
    DateTimeOffset RedactedAt)
{
    public string Type => "file";
}
