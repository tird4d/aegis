using Aegis.Contracts.Models;

namespace Aegis.Intake.Ports;

// Port: where claims are stored. Adapter: Azure Cosmos DB, container "claims" (T1.7).
public interface IClaimStore
{
    Task<Claim?> GetAsync(Guid claimId);

    // Creates the claim and its step together (commit point, 1.10).
    // Returns false if the claim already exists (idempotency, 1.13).
    Task<bool> CreateAsync(Claim claim, ClaimStep step);
}