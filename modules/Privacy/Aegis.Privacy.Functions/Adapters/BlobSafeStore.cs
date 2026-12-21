using System.Text;
using Aegis.Privacy.Ports;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Aegis.Privacy.Functions.Adapters;

// Adapter: ISafeStore with the Blob container "claims-safe" (owner: module 3, 3.11).
public class BlobSafeStore(BlobServiceClient blobs) : ISafeStore
{
    private readonly BlobContainerClient safe = blobs.GetBlobContainerClient("claims-safe");

    public async Task<string> SaveAsync(Guid claimId, string fileId, string safeMarkdown)
    {
        var blob = safe.GetBlobClient($"{claimId}/{fileId}.md");

        // UploadAsync with options overwrites an existing blob: a retry is harmless.
        await blob.UploadAsync(new MemoryStream(Encoding.UTF8.GetBytes(safeMarkdown)), new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = "text/markdown; charset=utf-8" },
        });

        return $"{safe.Name}/{blob.Name}";
    }
}
