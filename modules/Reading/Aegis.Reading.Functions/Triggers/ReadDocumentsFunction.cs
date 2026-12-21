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
        logger.LogInformation("Reading documents of claim {ClaimId}", message.ClaimId);
        await handler.HandleAsync(message);
    }
}
