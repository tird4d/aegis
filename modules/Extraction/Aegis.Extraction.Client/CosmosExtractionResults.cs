using System.Net;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Microsoft.Azure.Cosmos;

namespace Aegis.Extraction.Client;

// Implementation of the window of module 4 (D.9). Internal: other modules only see IExtractionResults.
internal class CosmosExtractionResults(Container extractions) : IExtractionResults
{
    public async Task<ClaimFacts?> GetFactsAsync(Guid claimId)
    {
        try
        {
            // Point read: the facts document has id = "facts" in the partition of the claim.
            var response = await extractions.ReadItemAsync<ClaimFacts>("facts", new PartitionKey(claimId.ToString()));
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }
}
