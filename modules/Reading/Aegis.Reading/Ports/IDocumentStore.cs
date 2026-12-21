using Aegis.Contracts.Models;
using Aegis.Reading.Models;

namespace Aegis.Reading.Ports;

// Port: module 2's own data in the Cosmos container "documents". Adapter: Cosmos.
public interface IDocumentStore
{
    // The step of module 2 for this claim, or null if module 2 has not finished it yet (Q.9).
    Task<ClaimStep?> GetStepAsync(Guid claimId);

    // The documents already stored for this claim: files in this list are not read again (2.7).
    Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId);

    // Upsert: writing the same document twice is harmless.
    Task SaveDocumentAsync(DocumentRecord document);
    Task SaveStepAsync(ClaimStep step);
}
