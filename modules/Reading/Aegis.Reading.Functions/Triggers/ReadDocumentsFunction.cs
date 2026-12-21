using Aegis.Contracts.Messages;
using Aegis.Reading.Handlers;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Aegis.Reading.Functions.Triggers;

// The door of module 2: a message in "claim-received" → handler.
// No exception → the Host deletes the message. Exception → the message comes back; after 5 tries → poison queue.
public class ReadDocumentsFunction(ReadDocumentsHandler handler, ILogger<ReadDocumentsFunction> logger)
{
    [Function("ReadDocuments")]
    public async Task Run([QueueTrigger("claim-received", Connection = "ClaimQueue")] ClaimReceived message)
    {
        // Every log line inside this scope (also from the Azure SDKs) gets ClaimId and CorrelationId (spec 03).
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["ClaimId"] = message.ClaimId,
            ["CorrelationId"] = message.CorrelationId,
        });
        logger.LogInformation("Reading: reading documents of claim {ClaimId}", message.ClaimId);
        await handler.HandleAsync(message);
        logger.LogInformation("Reading: done with claim {ClaimId}", message.ClaimId);
    }
}
