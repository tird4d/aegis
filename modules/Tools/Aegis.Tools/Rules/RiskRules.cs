using Aegis.Contracts.Models;
using Aegis.Tools.Models;

namespace Aegis.Tools.Rules;

// The risk rules of 6.5. Each is small on purpose: one rule, one class, one test.
// A rule about files returns their ids in "files" (I.22), so the panel can open the right document.
// Ids, not file names: a file name may contain a person's name.

// Incident less than 30 days after the policy started.
public class IncidentSoonAfterPolicyStart : IRiskRule
{
    public const int Days = 30;

    public RiskSignal? Check(ClaimContext context)
    {
        if (context.Policy is not { } policy || context.Facts.Form.IncidentDate is not { } date)
            return null;
        var days = date.DayNumber - policy.ValidFrom.DayNumber;
        return days is >= 0 and < Days
            ? new("IncidentSoonAfterPolicyStart", new Dictionary<string, object?> { ["daysAfterPolicyStart"] = days })
            : null;
    }
}

// An invoice dated before the incident cannot be for the repair of this damage.
public class InvoiceDateBeforeIncident : IRiskRule
{
    public RiskSignal? Check(ClaimContext context)
    {
        if (context.Facts.Form.IncidentDate is not { } incident)
            return null;
        var early = context.Facts.Documents
            .Where(d => d.Invoice?.Date?.Value is { } invoiceDate && invoiceDate < incident)
            .ToList();
        return early.Count > 0
            ? new("InvoiceDateBeforeIncident", new Dictionary<string, object?> { ["incidentDate"] = incident, ["invoiceDates"] = early.Select(d => d.Invoice!.Date!.Value).ToList(), ["files"] = early.Select(d => d.Id).ToList() })
            : null;
    }
}

// The same file (same SHA-256) was already sent with another claim.
public class SameFileInOtherClaim : IRiskRule
{
    public RiskSignal? Check(ClaimContext context) =>
        context.FilesInOtherClaims.Count > 0
            ? new("SameFileInOtherClaim", new Dictionary<string, object?>
            {
                ["otherClaims"] = context.FilesInOtherClaims.Values.Max(),   // not the sum: one claim may share two files
                ["files"] = context.FilesInOtherClaims.Keys.ToList(),
            })
            : null;
}

// Two invoices of THIS claim with the same date and the same total: probably one invoice sent twice,
// e.g. as PDF and as photo (I.20). The hash cannot see it, because the files are different.
// The vendor is not compared: OCR may read the name differently. The rule only marks; the human decides.
public class PossibleDuplicateInvoice : IRiskRule
{
    public RiskSignal? Check(ClaimContext context)
    {
        var files = context.Facts.Documents
            .Where(d => d.DocumentType == DocumentType.Invoice && d.Invoice is { Date: not null, Total: not null })
            .GroupBy(d => (Date: d.Invoice!.Date!.Value, Total: d.Invoice.Total!.Value))
            .Where(group => group.Count() > 1)
            .SelectMany(group => group.Select(d => d.Id))
            .ToList();
        return files.Count > 0
            ? new("PossibleDuplicateInvoice", new Dictionary<string, object?> { ["files"] = files })
            : null;
    }
}

// A value failed grounding (4.11) or a document could not be classified (4.5).
public class UnverifiedOrUnclassified : IRiskRule
{
    public RiskSignal? Check(ClaimContext context)
    {
        var docs = context.Facts.Documents;
        var unverified = docs.SelectMany(d => d.Unverified).Distinct().ToList();
        var unclassified = docs.Count(d => d.DocumentType == DocumentType.Other);
        var files = docs.Where(d => d.Unverified.Count > 0 || d.DocumentType == DocumentType.Other).Select(d => d.Id).ToList();
        return files.Count > 0
            ? new("UnverifiedOrUnclassified", new Dictionary<string, object?> { ["unverifiedFields"] = unverified, ["unclassifiedDocuments"] = unclassified, ["files"] = files })
            : null;
    }
}
