using Aegis.Contracts.Tracing;
using Aegis.Contracts.Messages;
using Aegis.Privacy.Handlers;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Aegis.Privacy.Functions.Triggers;

// The door of module 3: a message in "claim-read" → handler.
// No exception → the Host deletes the message. Exception (also a leak, 3.9) → the message comes back;
// after 5 tries → poison queue.
public class RedactClaimFunction(RedactClaimHandler handler, ILogger<RedactClaimFunction> logger)
{
    [Function("RedactClaim")]
    public async Task Run([QueueTrigger("claim-read", Connection = "ClaimQueue")] ClaimRead message)
    {
        // Join the claim's trace (I.14): everything below, also the step we write at the end, is part of it.
        using var trace = ClaimTrace.Continue(message.TraceParent, "RedactClaim");

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["ClaimId"] = message.ClaimId,
            ["CorrelationId"] = message.CorrelationId,
        });
        // Never log texts or values here: only IDs (P.3).
        logger.LogInformation("Privacy: redacting claim {ClaimId}", message.ClaimId);
        await handler.HandleAsync(message);
        logger.LogInformation("Privacy: done with claim {ClaimId}", message.ClaimId);
    }
}
