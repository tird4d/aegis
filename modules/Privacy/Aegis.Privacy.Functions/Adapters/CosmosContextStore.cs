using System.Net;
using Aegis.Contracts.Models;
using Aegis.Privacy.Models;
using Aegis.Privacy.Ports;
using Microsoft.Azure.Cosmos;

namespace Aegis.Privacy.Functions.Adapters;

// Adapter: IContextStore with the Cosmos container "contexts" (owner: module 3, partition key /claimId).
// One partition per claim: one "file" document per file, one "form" document, one "step" document.
public class CosmosContextStore(Container container) : IContextStore
{
    public async Task<ClaimStep?> GetStepAsync(Guid claimId)
    {
        try
        {
            var response = await container.ReadItemAsync<ClaimStep>("step", Key(claimId));
            return response.Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    // Upserts: writing the same document twice is harmless (Q.9).
    public Task SaveFileAsync(SafeFileRecord file) => container.UpsertItemAsync(file, Key(file.ClaimId));
    public Task SaveFormAsync(FormContext form) => container.UpsertItemAsync(form, Key(form.ClaimId));
    public Task SaveStepAsync(ClaimStep step) => container.UpsertItemAsync(step, Key(step.ClaimId));

    private static PartitionKey Key(Guid claimId) => new(claimId.ToString());
}
