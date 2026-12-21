using Aegis.Privacy.Models;

namespace Aegis.Privacy.Ports;

// Port: the Cosmos container "pii-vault" (3.12). Only module 3 writes to it.
public interface IVaultStore
{
    // Upsert of the one vault document of the claim.
    Task SaveAsync(PiiVault vault);
}
