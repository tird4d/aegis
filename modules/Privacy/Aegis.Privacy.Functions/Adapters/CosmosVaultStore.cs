using Aegis.Privacy.Models;
using Aegis.Privacy.Ports;
using Microsoft.Azure.Cosmos;

namespace Aegis.Privacy.Functions.Adapters;

// Adapter: IVaultStore with the Cosmos container "pii-vault" (owner: module 3, 3.12).
public class CosmosVaultStore(Container container) : IVaultStore
{
    public Task SaveAsync(PiiVault vault) =>
        container.UpsertItemAsync(vault, new PartitionKey(vault.ClaimId.ToString()));
}
