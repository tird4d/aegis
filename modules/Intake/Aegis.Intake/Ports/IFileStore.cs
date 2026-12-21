namespace Aegis.Intake.Ports;

// Port: where original files are stored. Adapter: Azure Blob Storage (T1.7).
public interface IFileStore
{
    // blobName is "{fileId}{extension}", e.g. "d663640088750cf1.pdf" (1.15).
    // Returns the full path where the file was stored, e.g. "claims/{claimId}/d663640088750cf1.pdf".
    Task<string> SaveAsync(Guid claimId, string blobName, Stream content, string contentType);
}