namespace Aegis.Intake;

// Port: where original files are stored. Adapter: Azure Blob Storage (T1.7).
public interface IFileStore
{
    // Returns the full path where the file was stored, e.g. "claims/{claimId}/{fileId}".
    Task<string> SaveAsync(Guid claimId, string fileId, Stream content, string contentType);
}