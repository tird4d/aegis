using Aegis.Contracts.Models;

namespace Aegis.Review.Models;

public enum QueueStatus
{
    Open,       // the agent is done, the human must decide
    Stuck,      // no result, and it will not come by itself
    Running,    // in the pipeline
    Decided,
}

// One row of the work queue (7.1, page 1). Every claim has a row, also one the agent never reached.
public record QueueItem(
    Guid ClaimId,
    string CustomerName,
    string PolicyNumber,
    PerilType Peril,
    DateTimeOffset ReceivedAt,
    int FileCount,
    decimal? InvoiceTotal,                 // null = no result yet
    Recommendation? Recommendation,        // null = no result yet
    IReadOnlyList<string> Hints,           // German texts: warnings and missing documents
    QueueStatus Status,
    string StatusDetail);                  // German: since when, which step, or which decision
