using Aegis.Contracts.Tracing;

namespace Aegis.Contracts.Messages;

// Queue message "claim-extracted": module 4 is done, module 5 (agent) can start (5.4).
// Only IDs, no data (Q.4); same shape as ClaimReceived.
public record ClaimExtracted(Guid ClaimId, Guid CorrelationId, int Version)
{
    // The claim's trace (I.14): the receiving module continues it with ClaimTrace.Continue.
    public string? TraceParent { get; init; } = ClaimTrace.Current;
}
