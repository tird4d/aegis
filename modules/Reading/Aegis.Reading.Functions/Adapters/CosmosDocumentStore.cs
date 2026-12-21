using System.Net;
using Aegis.Contracts.Models;
using Aegis.Reading.Models;
using Aegis.Reading.Ports;
using Microsoft.Azure.Cosmos;

namespace Aegis.Reading.Functions.Adapters;

// Adapter: IDocumentStore with the Cosmos container "documents" (owner: module 2, partition key /claimId).
// One partition per claim holds one DocumentRecord per file (id = fileId) and one step document (id = "step").
public class CosmosDocumentStore(Container container) : IDocumentStore
{
    private const string StepId = "step";

    public async Task<ClaimStep?> GetStepAsync(Guid claimId)
    {
        try
        {
            var response = await container.ReadItemAsync<ClaimStep>(StepId, Key(claimId));
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId)
    {
        // All documents of this claim except the step: a query inside one partition (cheap).
        var query = new QueryDefinition("SELECT * FROM c WHERE c.id != @stepId").WithParameter("@stepId", StepId);
        var iterator = container.GetItemQueryIterator<DocumentRecord>(
            query, requestOptions: new QueryRequestOptions { PartitionKey = Key(claimId) });

        var result = new List<DocumentRecord>();
        while (iterator.HasMoreResults)
            result.AddRange(await iterator.ReadNextAsync());
        return result;
    }

    // Upsert: writing the same document twice is harmless (2.7, Q.9).
    public Task SaveDocumentAsync(DocumentRecord document) =>
        container.UpsertItemAsync(document, Key(document.ClaimId));

    public Task SaveStepAsync(ClaimStep step) =>
        container.UpsertItemAsync(step, Key(step.ClaimId));

    private static PartitionKey Key(Guid claimId) => new(claimId.ToString());
}
