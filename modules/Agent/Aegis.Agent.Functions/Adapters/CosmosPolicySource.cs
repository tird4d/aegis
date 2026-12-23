using System.Net;
using Aegis.Tools.Models;
using Aegis.Tools.Ports;
using Microsoft.Azure.Cosmos;

namespace Aegis.Agent.Functions.Adapters;

// Adapter: IPolicySource with the Cosmos container "policies" (owner: module 6, filled by tools/Aegis.Seed).
// Later another adapter can read the policy from a document (RAG) or an MCP server; the tools stay the same.
public class CosmosPolicySource(Container container) : IPolicySource
{
    public async Task<Policy?> GetAsync(string policyNumber)
    {
        try
        {
            return (await container.ReadItemAsync<Policy>(policyNumber, new PartitionKey(policyNumber))).Resource;
        }
        catch (CosmosException e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }
}
