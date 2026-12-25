using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Microsoft.Azure.Cosmos;

namespace Aegis.Intake.Client;

internal class CosmosClaimList(Container container) : IClaimList
{
    public async Task<IReadOnlyList<Claim>> ListAsync(int max)
    {
        // Over all partitions (all claims): fine for a work queue of a few hundred claims.
        var query = new QueryDefinition("SELECT TOP @max * FROM c WHERE c.type = 'claim' ORDER BY c.receivedAt DESC")
            .WithParameter("@max", max);
        using var iterator = container.GetItemQueryIterator<Claim>(query);

        var result = new List<Claim>();
        while (iterator.HasMoreResults)
            result.AddRange(await iterator.ReadNextAsync());
        return result;
    }
}
