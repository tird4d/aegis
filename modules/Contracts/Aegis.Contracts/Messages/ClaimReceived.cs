using Aegis.Contracts.Tracing;

namespace Aegis.Contracts.Messages;

// Queue message "claim-received": module 1 is done, module 2 can start (1.4).
// Only IDs, no data (claim check pattern, Q.4): the receiver reads the claim itself.
// Version: which round of the claim this is. Always 1 for now; new files later (1.12) need it (I.3).
public record ClaimReceived(Guid ClaimId, Guid CorrelationId, int Version)
{
    // The claim's trace (I.14): the receiving module continues it with ClaimTrace.Continue.
    public string? TraceParent { get; init; } = ClaimTrace.Current;
}
