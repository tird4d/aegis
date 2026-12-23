using System.Net;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Microsoft.Azure.Cosmos;

namespace Aegis.Intake.Client;

// Implementation of the window of module 1 (D.9). Internal: other modules only see IClaimReader.
internal class CosmosClaimReader(Container container) : IClaimReader
{
    public async Task<Claim?> GetAsync(Guid claimId)
    {
        var id = claimId.ToString();
        try
        {
            // Point read: the claim document has id = claimId and partition key = claimId (D.8).
            var response = await container.ReadItemAsync<Claim>(id, new PartitionKey(id));
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<int> CountOtherClaimsWithFileAsync(string sha256, Guid claimId)
    {
        // Cross-partition query over all claims (fine for a prototype; with many claims: a hash index container).
        var query = new QueryDefinition(
                "SELECT VALUE COUNT(1) FROM c JOIN f IN c.files " +
                "WHERE c.type = 'claim' AND f.sha256 = @sha256 AND c.claimId != @claimId")
            .WithParameter("@sha256", sha256)
            .WithParameter("@claimId", claimId.ToString());

        using var iterator = container.GetItemQueryIterator<int>(query);
        var count = 0;
        while (iterator.HasMoreResults)
            count += (await iterator.ReadNextAsync()).Sum();
        return count;
    }
}
