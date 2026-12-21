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
}
