namespace Aegis.Privacy.Ports;

// Port: the safe markdown in Blob Storage. Adapter: Blob container "claims-safe" (3.11).
public interface ISafeStore
{
    // Saves at "claims-safe/{claimId}/{fileId}.md" and returns this path. Overwrites: a retry is harmless.
    Task<string> SaveAsync(Guid claimId, string fileId, string safeMarkdown);
}
