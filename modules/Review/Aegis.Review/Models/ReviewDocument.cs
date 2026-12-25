using Aegis.Contracts.Models;

namespace Aegis.Review.Models;

// One file of the claim as the human sees it (spec 10, decision F): what modules 1, 2 and 4 know about it.
public record ReviewDocument(
    string FileId,
    string FileName,
    string ContentType,                // checked by module 1: PDF, JPG or PNG
    ReadOutcome? Outcome,              // module 2; null = not read yet
    DateTimeOffset? ReadAt,
    FileExtraction? Facts,             // module 4; null for a file that could not be read
    IReadOnlyList<string> Warnings)    // codes of the risk rules that name this file
{
    public bool IsInvoice => Facts?.DocumentType == DocumentType.Invoice;
    public bool NeedsNewCopy => Outcome is ReadOutcome.Unreadable or ReadOutcome.LowQuality;
    public decimal InvoiceTotal => IsInvoice ? Facts!.Invoice?.Total?.Value ?? 0 : 0;
}

// What the tool CalculatePayout used, so the panel can calculate again with fewer invoices.
public record PayoutBasis(decimal Deductible, decimal SumInsured, decimal Payout);
