using Aegis.Contracts.Models;
using Aegis.Extraction.Models;

namespace Aegis.Extraction.Ports;

// Port: module 4's own data in the Cosmos container "extractions" (4.14). Adapter: Cosmos.
public interface IExtractionStore
{
    // The step of module 4 for this claim, or null if not finished yet (Q.9).
    Task<ClaimStep?> GetStepAsync(Guid claimId);

    // Files already extracted in an earlier try: they are not sent to the LLM again (cost).
    Task<IReadOnlyList<FileExtraction>> GetFilesAsync(Guid claimId);

    // Upserts: writing the same document twice is harmless.
    Task SaveFileAsync(FileExtraction file);
    Task SaveFactsAsync(ClaimFacts facts);
    Task SaveStepAsync(ClaimStep step);
}
