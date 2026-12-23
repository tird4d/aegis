using System.Net;
using Aegis.Agent.Models;
using Aegis.Agent.Ports;
using Aegis.Contracts.Models;
using Microsoft.Azure.Cosmos;

namespace Aegis.Agent.Functions.Adapters;

// Adapter: IAgentRunStore with the Cosmos container "agent-runs" (owner: module 5, partition key /claimId).
// One partition per claim: one "run" document and one "step" document.
public class CosmosAgentRunStore(Container container) : IAgentRunStore
{
    public async Task<ClaimStep?> GetStepAsync(Guid claimId)
    {
        try
        {
            return (await container.ReadItemAsync<ClaimStep>("step", Key(claimId))).Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task SaveRunAsync(AgentRun run) => container.UpsertItemAsync(run, Key(run.ClaimId));
    public Task SaveStepAsync(ClaimStep step) => container.UpsertItemAsync(step, Key(step.ClaimId));

    private static PartitionKey Key(Guid claimId) => new(claimId.ToString());
}
