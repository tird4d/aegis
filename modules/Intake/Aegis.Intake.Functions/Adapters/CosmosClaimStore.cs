using System.Net;
using Aegis.Contracts.Models;
using Aegis.Intake.Ports;
using Microsoft.Azure.Cosmos;

namespace Aegis.Intake.Functions.Adapters;

// Adapter: IClaimStore with Azure Cosmos DB, container "claims", partition key /claimId (D.8).
public class CosmosClaimStore(Container container) : IClaimStore
{
    public async Task<Claim?> GetAsync(Guid claimId)
    {
        var id = claimId.ToString();
        try
        {
            // Point read: id + partition key, about 1 RU.
            var response = await container.ReadItemAsync<Claim>(id, new PartitionKey(id));
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<bool> CreateAsync(Claim claim, ClaimStep step)
    {
        // Both documents are in the same partition, so one transactional batch writes both or nothing (1.10).
        var batch = container.CreateTransactionalBatch(new PartitionKey(claim.ClaimId.ToString()))
            .CreateItem(claim)
            .CreateItem(step);

        using var response = await batch.ExecuteAsync();

        if (response.StatusCode == HttpStatusCode.Conflict)
            return false; // already created by a parallel request (1.13)

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Saving claim {claim.ClaimId} failed: {response.StatusCode}");

        return true;
    }
}