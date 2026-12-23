using Aegis.Contracts.Models;
using Aegis.Tools.Models;

namespace Aegis.Tools.Rules;

// The four risk rules of 6.5. Each is small on purpose: one rule, one class, one test.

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
            .Select(d => d.Invoice!.Date!.Value)
            .ToList();
        return early.Count > 0
            ? new("InvoiceDateBeforeIncident", new Dictionary<string, object?> { ["incidentDate"] = incident, ["invoiceDates"] = early })
            : null;
    }
}

// The same file (same SHA-256) was already sent with another claim.
public class SameFileInOtherClaim : IRiskRule
{
    public RiskSignal? Check(ClaimContext context) =>
        context.OtherClaimsWithSameFile > 0
            ? new("SameFileInOtherClaim", new Dictionary<string, object?> { ["otherClaims"] = context.OtherClaimsWithSameFile })
            : null;
}

// A value failed grounding (4.11) or a document could not be classified (4.5).
public class UnverifiedOrUnclassified : IRiskRule
{
    public RiskSignal? Check(ClaimContext context)
    {
        var docs = context.Facts.Documents;
        var unverified = docs.SelectMany(d => d.Unverified).Distinct().ToList();
        var unclassified = docs.Count(d => d.DocumentType == DocumentType.Other);
        return unverified.Count > 0 || unclassified > 0
            ? new("UnverifiedOrUnclassified", new Dictionary<string, object?> { ["unverifiedFields"] = unverified, ["unclassifiedDocuments"] = unclassified })
            : null;
    }
}
