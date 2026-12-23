using System.Net;
using Aegis.Contracts.Models;
using Aegis.Review.Models;
using Aegis.Review.Ports;
using Microsoft.Azure.Cosmos;

namespace Aegis.Review.Web.Adapters;

// Adapter: IDecisionStore with the Cosmos container "decisions" (owner: module 7, partition key /claimId).
public class CosmosDecisionStore(Container container) : IDecisionStore
{
    public async Task<ReviewDecision?> GetAsync(Guid claimId)
    {
        try
        {
            return (await container.ReadItemAsync<ReviewDecision>("decision", Key(claimId))).Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<ReviewDecision>> ListAsync(IReadOnlyList<Guid> claimIds)
    {
        // Over all partitions, only the claims on the current page of the queue.
        var query = new QueryDefinition("SELECT * FROM c WHERE c.type = 'decision' AND ARRAY_CONTAINS(@ids, c.claimId)")
            .WithParameter("@ids", claimIds.Select(id => id.ToString()).ToArray());
        using var iterator = container.GetItemQueryIterator<ReviewDecision>(query);

        var result = new List<ReviewDecision>();
        while (iterator.HasMoreResults)
            result.AddRange(await iterator.ReadNextAsync());
        return result;
    }

    public Task SaveAsync(ReviewDecision decision) => container.UpsertItemAsync(decision, Key(decision.ClaimId));
    public Task SaveStepAsync(ClaimStep step) => container.UpsertItemAsync(step, Key(step.ClaimId));

    private static PartitionKey Key(Guid claimId) => new(claimId.ToString());
}
