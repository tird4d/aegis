using Aegis.Contracts.Messages;
using Aegis.Extraction.Handlers;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Aegis.Extraction.Functions.Triggers;

// The door of module 4: a message in "claim-redacted" → handler.
// No exception → the Host deletes the message. Exception → the message comes back; after 5 tries → poison queue.
public class ExtractFactsFunction(ExtractFactsHandler handler, ILogger<ExtractFactsFunction> logger)
{
    [Function("ExtractFacts")]
    public async Task Run([QueueTrigger("claim-redacted", Connection = "ClaimQueue")] ClaimRedacted message)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["ClaimId"] = message.ClaimId,
            ["CorrelationId"] = message.CorrelationId,
        });
        logger.LogInformation("Extraction: extracting facts of claim {ClaimId}", message.ClaimId);
        await handler.HandleAsync(message);
        logger.LogInformation("Extraction: done with claim {ClaimId}", message.ClaimId);
    }
}
