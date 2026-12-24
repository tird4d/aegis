using Aegis.Contracts.Tracing;

namespace Aegis.Contracts.Messages;

// Queue message "claim-read": module 2 is done, module 3 (Privacy) can start (2.6).
// Only IDs, no data (Q.4); same shape as ClaimReceived.
public record ClaimRead(Guid ClaimId, Guid CorrelationId, int Version)
{
    // The claim's trace (I.14): the receiving module continues it with ClaimTrace.Continue.
    public string? TraceParent { get; init; } = ClaimTrace.Current;
}
