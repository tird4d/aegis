using Aegis.Contracts.Models;

namespace Aegis.Contracts.Readers;

// The "window" of module 4 (D.9): other modules read the extracted facts only through this interface.
// Module 4 implements it in Aegis.Extraction.Client.
public interface IExtractionResults
{
    // Everything module 4 knows about a claim, or null if module 4 has not finished it.
    Task<ClaimFacts?> GetFactsAsync(Guid claimId);
}
