using Aegis.Contracts.Models;
using Aegis.Privacy.Models;

namespace Aegis.Privacy.Ports;

// Port: module 3's own data in the Cosmos container "contexts" (3.11). Adapter: Cosmos.
public interface IContextStore
{
    // The step of module 3 for this claim, or null if not finished yet (Q.9).
    Task<ClaimStep?> GetStepAsync(Guid claimId);

    // Upserts: writing the same document twice is harmless.
    Task SaveFileAsync(SafeFileRecord file);
    Task SaveFormAsync(FormContext form);
    Task SaveStepAsync(ClaimStep step);
}
