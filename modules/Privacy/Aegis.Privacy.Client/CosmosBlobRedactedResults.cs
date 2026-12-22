using System.Net;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;

namespace Aegis.Privacy.Client;

// Implementation of the window of module 3 (D.9). Internal: other modules only see IRedactedResults.
// Metadata comes from Cosmos "contexts", the safe text from Blob "claims-safe". It has no access path to "pii-vault".
internal class CosmosBlobRedactedResults(Container contexts, BlobServiceClient blobs) : IRedactedResults
{
    public async Task<IReadOnlyList<SafeFileRecord>> GetFilesAsync(Guid claimId)
    {
        // The container also holds the form and the step, so we filter by type (D.10).
        var query = new QueryDefinition("SELECT * FROM c WHERE c.type = 'file'");
        var options = new QueryRequestOptions { PartitionKey = Key(claimId) };

        var result = new List<SafeFileRecord>();
        using var iterator = contexts.GetItemQueryIterator<SafeFileRecord>(query, requestOptions: options);
        while (iterator.HasMoreResults)
        {
            result.AddRange(await iterator.ReadNextAsync());
        }
        return result;
    }

    public async Task<string> ReadSafeTextAsync(string safePath)
    {
        // safePath includes the container name: "claims-safe/{claimId}/{fileId}.md".
        var slash = safePath.IndexOf('/');
        var blob = blobs.GetBlobContainerClient(safePath[..slash]).GetBlobClient(safePath[(slash + 1)..]);

        var content = await blob.DownloadContentAsync();
        return content.Value.Content.ToString();
    }

    public async Task<FormContext?> GetFormAsync(Guid claimId)
    {
        try
        {
            // Point read: the form document has id = "form" in the partition of the claim.
            var response = await contexts.ReadItemAsync<FormContext>("form", Key(claimId));
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private static PartitionKey Key(Guid claimId) => new(claimId.ToString());
}
