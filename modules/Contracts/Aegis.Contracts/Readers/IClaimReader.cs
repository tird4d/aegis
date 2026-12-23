using Aegis.Contracts.Models;

namespace Aegis.Contracts.Readers;

// The "window" of module 1 (D.9): other modules read a claim only through this interface,
// never from the Cosmos container directly. Module 1 implements it in Aegis.Intake.Client.
public interface IClaimReader
{
    // Null if there is no claim with this id.
    Task<Claim?> GetAsync(Guid claimId);

    // How many OTHER claims contain a file with this SHA-256 (risk signal "same file in another claim", 6.5).
    // Only a number: the caller learns nothing about the other claims.
    Task<int> CountOtherClaimsWithFileAsync(string sha256, Guid claimId);
}
