using System.Net;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Microsoft.Azure.Cosmos;

namespace Aegis.Agent.Client;

// Implementation of the window of module 5 (D.9). Internal: other modules only see IAgentResults.
internal class CosmosAgentResults(Container runs) : IAgentResults
{
    public async Task<AgentRun?> GetRunAsync(Guid claimId)
    {
        try
        {
            // Point read: the run document has id = "run" in the partition of the claim.
            return (await runs.ReadItemAsync<AgentRun>("run", new PartitionKey(claimId.ToString()))).Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<AgentRun>> ListRunsAsync(int max)
    {
        // Over all partitions (all claims): fine for a work queue of a few hundred claims.
        var query = new QueryDefinition("SELECT TOP @max * FROM c WHERE c.type = 'run' ORDER BY c.ranAt DESC")
            .WithParameter("@max", max);
        using var iterator = runs.GetItemQueryIterator<AgentRun>(query);

        var result = new List<AgentRun>();
        while (iterator.HasMoreResults)
            result.AddRange(await iterator.ReadNextAsync());
        return result;
    }
}
