namespace Aegis.Extraction.Models;

// One document per file in the Cosmos container "extractions" (4.14). Owner: module 4.
// Only one of Invoice / Receipt / PoliceReport is set, depending on DocumentType; Photo, Other and
// Sensitive have none. No PII: values contain tokens like [PERSON_1] at most.
public record FileExtraction(
    string Id,                         // = fileId, the same id as in modules 2 and 3
    Guid ClaimId,                      // partition key /claimId
    string FileName,
    DocumentType DocumentType,
    InvoiceFacts? Invoice,             // also for Estimate
    ReceiptFacts? Receipt,
    PoliceReportFacts? PoliceReport,
    IReadOnlyList<string> Unverified,  // fields set to null because the quote was not in the text (4.11)
    string? PromptVersion,             // e.g. "invoice@1a2b3c4d" (4.13); null if no LLM was called
    string? Model,                     // e.g. "gpt-5.4-mini-2026-03-17"
    int InputTokens,                   // both LLM calls together, for cost (Observability)
    int OutputTokens,
    DateTimeOffset ExtractedAt)
{
    public string Type => "file";
}
