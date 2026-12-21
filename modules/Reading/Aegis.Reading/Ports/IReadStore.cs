namespace Aegis.Reading.Ports;

// Port: files in Blob Storage. Adapter: Blob.
public interface IReadStore
{
    // Opens an original file of module 1, e.g. "claims/{claimId}/{fileId}.pdf" (read only).
    Task<Stream> OpenOriginalAsync(string sourcePath);

    // Saves the markdown at "claims-read/{claimId}/{fileId}.md" and returns this path (2.2, I.13).
    Task<string> SaveMarkdownAsync(Guid claimId, string fileId, string markdown);
}
