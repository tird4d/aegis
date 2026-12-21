using Aegis.Contracts.Models;

namespace Aegis.Contracts.Readers;

// The "window" of module 1 (D.9): other modules read a claim only through this interface,
// never from the Cosmos container directly. Module 1 implements it in Aegis.Intake.Client.
public interface IClaimReader
{
    // Null if there is no claim with this id.
    Task<Claim?> GetAsync(Guid claimId);
}
