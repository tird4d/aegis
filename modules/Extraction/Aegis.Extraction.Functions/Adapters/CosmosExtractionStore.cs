using System.Net;
using Aegis.Contracts.Models;
using Aegis.Extraction.Models;
using Aegis.Extraction.Ports;
using Microsoft.Azure.Cosmos;

namespace Aegis.Extraction.Functions.Adapters;

// Adapter: IExtractionStore with the Cosmos container "extractions" (owner: module 4, partition key /claimId).
// One partition per claim: one "file" document per file, one "facts" document, one "step" document (4.14).
public class CosmosExtractionStore(Container container) : IExtractionStore
{
    public async Task<ClaimStep?> GetStepAsync(Guid claimId)
    {
        try
        {
            var response = await container.ReadItemAsync<ClaimStep>("step", Key(claimId));
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<FileExtraction>> GetFilesAsync(Guid claimId)
    {
        var query = new QueryDefinition("SELECT * FROM c WHERE c.type = 'file'");
        using var iterator = container.GetItemQueryIterator<FileExtraction>(
            query, requestOptions: new QueryRequestOptions { PartitionKey = Key(claimId) });

        var result = new List<FileExtraction>();
        while (iterator.HasMoreResults)
            result.AddRange(await iterator.ReadNextAsync());
        return result;
    }

    // Upserts: writing the same document twice is harmless (Q.9).
    public Task SaveFileAsync(FileExtraction file) => container.UpsertItemAsync(file, Key(file.ClaimId));
    public Task SaveFactsAsync(ClaimFacts facts) => container.UpsertItemAsync(facts, Key(facts.ClaimId));
    public Task SaveStepAsync(ClaimStep step) => container.UpsertItemAsync(step, Key(step.ClaimId));

    private static PartitionKey Key(Guid claimId) => new(claimId.ToString());
}
