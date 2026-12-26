using Aegis.Contracts;
using Aegis.Contracts.Messages;
using Aegis.Dispatcher.Handlers;
using Aegis.Dispatcher.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Aegis.Dispatcher.Functions.Triggers;

// The route table of the whole pipeline (Q.6): one function per module container.
//   container of module N  →  queue of module N+1
// Each function reads the Change Feed of one container. "leases" stores how far each one has read;
// the prefix keeps the bookmarks of the functions apart.
//
// Note (@Tirdad): if the bookmarks in "leases" are deleted, a trigger starts from "now", not from the beginning,
// and changes it had not read yet are missed. To read everything again, add to the trigger:
//   StartFromBeginning = true
// (It only counts when there is no bookmark yet.)
public class DispatchFunctions(DispatchHandler handler, ILogger<DispatchFunctions> logger)
{
    // Module 1 · Intake → module 2 · Reading
    [Function("FromIntake")]
    [ExponentialBackoffRetry(-1, "00:00:05", "00:05:00")] // retry forever, so the bookmark never moves past a failure (Q.7)
    public async Task FromIntake(
        [CosmosDBTrigger(CosmosNames.Database, "claims", Connection = "Cosmos",
            LeaseContainerName = "leases", LeaseContainerPrefix = "intake-")] IReadOnlyList<StepChange> changes)
    {
        await handler.DispatchAsync(changes, "claim-received",
            c => new ClaimReceived(c.ClaimId, c.CorrelationId, Version: 1),
            onSent: c => Log(c, "claim-received"));
    }

    // Module 2 · Reading → module 3 · Privacy
    [Function("FromReading")]
    [ExponentialBackoffRetry(-1, "00:00:05", "00:05:00")]
    public async Task FromReading(
        [CosmosDBTrigger(CosmosNames.Database, "documents", Connection = "Cosmos",
            LeaseContainerName = "leases", LeaseContainerPrefix = "reading-")] IReadOnlyList<StepChange> changes)
    {
        await handler.DispatchAsync(changes, "claim-read",
            c => new ClaimRead(c.ClaimId, c.CorrelationId, Version: 1),
            onSent: c => Log(c, "claim-read"));
    }

    // Module 3 · Privacy → module 4 · Extraction
    [Function("FromPrivacy")]
    [ExponentialBackoffRetry(-1, "00:00:05", "00:05:00")]
    public async Task FromPrivacy(
        [CosmosDBTrigger(CosmosNames.Database, "contexts", Connection = "Cosmos",
            LeaseContainerName = "leases", LeaseContainerPrefix = "privacy-")] IReadOnlyList<StepChange> changes)
    {
        await handler.DispatchAsync(changes, "claim-redacted",
            c => new ClaimRedacted(c.ClaimId, c.CorrelationId, Version: 1),
            onSent: c => Log(c, "claim-redacted"));
    }

    // Module 4 · Extraction → module 5 · Agent
    [Function("FromExtraction")]
    [ExponentialBackoffRetry(-1, "00:00:05", "00:05:00")]
    public async Task FromExtraction(
        [CosmosDBTrigger(CosmosNames.Database, "extractions", Connection = "Cosmos",
            LeaseContainerName = "leases", LeaseContainerPrefix = "extraction-")] IReadOnlyList<StepChange> changes)
    {
        await handler.DispatchAsync(changes, "claim-extracted",
            c => new ClaimExtracted(c.ClaimId, c.CorrelationId, Version: 1),
            onSent: c => Log(c, "claim-extracted"));
    }

    // One log line per message, inside a scope: ClaimId and CorrelationId become searchable fields (spec 03).
    // Called by the handler inside the claim's span, so this line is part of the claim's trace (I.14).
    private void Log(StepChange change, string queue)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["ClaimId"] = change.ClaimId,
            ["CorrelationId"] = change.CorrelationId,
        });
        logger.LogInformation("Dispatcher: sent message to {Queue} for claim {ClaimId}", queue, change.ClaimId);
    }
}
