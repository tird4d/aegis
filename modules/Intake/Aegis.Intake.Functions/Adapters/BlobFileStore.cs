using Aegis.Intake.Ports;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs;

namespace Aegis.Intake.Functions.Adapters;

// Adapter: IFileStore with Azure Blob Storage. Original files go to claims/{claimId}/{fileId}{extension} (1.2, 1.11, 1.15).
public class BlobFileStore(BlobContainerClient container) : IFileStore
{
    public async Task<string> SaveAsync(Guid claimId, string blobName, Stream content, string contentType)
    {
        var blob = container.GetBlobClient($"{claimId}/{blobName}");

        // Same fileId = same content, so overwriting on a retry is harmless.
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
        });

        return $"{container.Name}/{blob.Name}";
    }
}