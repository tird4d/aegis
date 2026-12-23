using System.Net;
using Aegis.Contracts.Readers;
using Microsoft.Azure.Cosmos;

namespace Aegis.Privacy.Client;

// Implementation of the vault window (7.3). Internal; reads only the "vault" document of one claim.
internal class CosmosPiiVaultReader(Container vault) : IPiiVaultReader
{
    // Only the two fields we need from the stored PiiVault document.
    private record VaultEntry(string Token, string Value);
    private record VaultDocument(IReadOnlyList<VaultEntry> Entries);

    public async Task<IReadOnlyDictionary<string, string>> GetTokensAsync(Guid claimId)
    {
        try
        {
            var key = claimId.ToString();
            var document = (await vault.ReadItemAsync<VaultDocument>(key, new PartitionKey(key))).Resource;
            return document.Entries.ToDictionary(e => e.Token, e => e.Value);
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return new Dictionary<string, string>();
        }
    }
}
