using Aegis.Contracts.Models;

namespace Aegis.Contracts.Readers;

// The "window" of module 2 (D.9): other modules read the results of document reading only through
// this interface, never from its Cosmos container or Blob container directly.
// Module 2 implements it in Aegis.Reading.Client.
public interface IReadResults
{
    // All files of a claim with their outcome. Empty if module 2 has not read anything yet.
    Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId);

    // The markdown of one file; readPath comes from DocumentRecord.ReadPath.
    Task<string> ReadMarkdownAsync(string readPath);
}
