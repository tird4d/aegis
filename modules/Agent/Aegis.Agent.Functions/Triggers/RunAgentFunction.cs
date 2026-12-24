using Aegis.Contracts.Tracing;
using Aegis.Agent.Handlers;
using Aegis.Contracts.Messages;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Aegis.Agent.Functions.Triggers;

// The door of module 5: a message in "claim-extracted" → handler.
// No exception → the Host deletes the message. Exception → the message comes back; after 5 tries → poison queue.
public class RunAgentFunction(RunAgentHandler handler, ILogger<RunAgentFunction> logger)
{
    [Function("RunAgent")]
    public async Task Run([QueueTrigger("claim-extracted", Connection = "ClaimQueue")] ClaimExtracted message)
    {
        // Join the claim's trace (I.14): everything below, also the step we write at the end, is part of it.
        using var trace = ClaimTrace.Continue(message.TraceParent, "RunAgent");

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["ClaimId"] = message.ClaimId,
            ["CorrelationId"] = message.CorrelationId,
        });
        logger.LogInformation("Agent: checking claim {ClaimId}", message.ClaimId);
        await handler.HandleAsync(message);
        logger.LogInformation("Agent: done with claim {ClaimId}", message.ClaimId);
    }
}
