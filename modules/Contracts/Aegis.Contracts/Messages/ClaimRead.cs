namespace Aegis.Contracts.Messages;

// Queue message "claim-read": module 2 is done, module 3 (Privacy) can start (2.6).
// Only IDs, no data (Q.4); same shape as ClaimReceived.
public record ClaimRead(Guid ClaimId, Guid CorrelationId, int Version);
