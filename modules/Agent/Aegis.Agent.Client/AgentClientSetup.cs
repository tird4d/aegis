using Aegis.Contracts;
using Aegis.Contracts.Json;
using Aegis.Contracts.Readers;
using Azure.Core;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;

namespace Aegis.Agent.Client;

// The only public entry of this project. A reader module calls it once in its Program.cs:
//     builder.Services.AddAgentResults(cosmosEndpoint, credential);
public static class AgentClientSetup
{
    public static IServiceCollection AddAgentResults(
        this IServiceCollection services, string cosmosEndpoint, TokenCredential credential)
    {
        // The same JSON format as module 5 writes (camelCase, enums as text).
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
        });

        var runs = cosmos.GetContainer(CosmosNames.Database, "agent-runs");
        return services.AddSingleton<IAgentResults>(new CosmosAgentResults(runs));
    }
}
