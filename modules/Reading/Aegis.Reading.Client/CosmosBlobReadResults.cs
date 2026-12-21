using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;

namespace Aegis.Reading.Client;

// Implementation of the window of module 2 (D.9). Internal: other modules only see IReadResults.
// Metadata comes from Cosmos "documents", the markdown from Blob "claims-read".
internal class CosmosBlobReadResults(Container documents, BlobServiceClient blobs) : IReadResults
{
    public async Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId)
    {
        // The container also holds the step of module 2, so we filter by type (D.10).
        var query = new QueryDefinition("SELECT * FROM c WHERE c.type = 'document'");
        var options = new QueryRequestOptions { PartitionKey = new PartitionKey(claimId.ToString()) };

        var result = new List<DocumentRecord>();
        using var iterator = documents.GetItemQueryIterator<DocumentRecord>(query, requestOptions: options);
        while (iterator.HasMoreResults)
        {
            result.AddRange(await iterator.ReadNextAsync());
        }
        return result;
    }

    public async Task<string> ReadMarkdownAsync(string readPath)
    {
        // readPath includes the container name: "claims-read/{claimId}/{fileId}.md".
        var slash = readPath.IndexOf('/');
        var blob = blobs.GetBlobContainerClient(readPath[..slash]).GetBlobClient(readPath[(slash + 1)..]);

        var content = await blob.DownloadContentAsync();
        return content.Value.Content.ToString();
    }
}
