using Aegis.Contracts.Readers;
using Azure.Storage.Blobs;

namespace Aegis.Intake.Client;

// Implementation of the file window of module 1 (D.9). The path comes from the stored claim,
// never from the caller, so nobody can ask for a file outside this claim.
internal class BlobClaimFileReader(IClaimReader claims, BlobServiceClient blobs) : IClaimFileReader
{
    public async Task<ClaimFileContent?> OpenAsync(Guid claimId, string fileId)
    {
        var claim = await claims.GetAsync(claimId);
        if (claim?.Files.FirstOrDefault(f => f.FileId == fileId) is not { } file)
            return null;

        // BlobPath includes the container name: "claims/{claimId}/{fileId}.pdf".
        var slash = file.BlobPath.IndexOf('/');
        var blob = blobs.GetBlobContainerClient(file.BlobPath[..slash]).GetBlobClient(file.BlobPath[(slash + 1)..]);
        return new ClaimFileContent(await blob.OpenReadAsync(), file.ContentType);
    }
}
