using Aegis.Contracts.Tracing;

namespace Aegis.Contracts.Messages;

// Queue message "claim-redacted": module 3 is done, module 4 (agent) can start (3.10).
// Only IDs, no data (Q.4); same shape as ClaimReceived.
public record ClaimRedacted(Guid ClaimId, Guid CorrelationId, int Version)
{
    // The claim's trace (I.14): the receiving module continues it with ClaimTrace.Continue.
    public string? TraceParent { get; init; } = ClaimTrace.Current;
}
