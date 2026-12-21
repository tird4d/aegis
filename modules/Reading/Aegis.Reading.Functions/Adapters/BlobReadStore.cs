using System.Text;
using Aegis.Reading.Ports;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Aegis.Reading.Functions.Adapters;

// Adapter: IReadStore with Azure Blob Storage.
// Reads originals from "claims" (owner: module 1, read only); writes markdown to "claims-read" (owner: module 2, D.2, I.13).
public class BlobReadStore(BlobServiceClient blobs) : IReadStore
{
    private readonly BlobContainerClient read = blobs.GetBlobContainerClient("claims-read");

    public async Task<Stream> OpenOriginalAsync(string sourcePath)
    {
        // sourcePath includes the container name: "claims/{claimId}/{fileId}.pdf".
        var slash = sourcePath.IndexOf('/');
        var container = blobs.GetBlobContainerClient(sourcePath[..slash]);
        return await container.GetBlobClient(sourcePath[(slash + 1)..]).OpenReadAsync();
    }

    public async Task<string> SaveMarkdownAsync(Guid claimId, string fileId, string markdown)
    {
        var blob = read.GetBlobClient($"{claimId}/{fileId}.md");

        await blob.UploadAsync(new MemoryStream(Encoding.UTF8.GetBytes(markdown)), new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = "text/markdown; charset=utf-8" },
        });

        return $"{read.Name}/{blob.Name}";
    }
}
