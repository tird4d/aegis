using System.Text.Json.Serialization;
using System.Text.Json;
using Aegis.Contracts.Readers;
using Azure.Core;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;

namespace Aegis.Intake.Client;

// The only public entry of this project. A reader module calls it once in its Program.cs:
//     builder.Services.AddClaimReader(cosmosEndpoint, credential);
// Where and how module 1 stores claims (database, container, JSON format) stays in here.
public static class IntakeClientSetup
{
    public static IServiceCollection AddClaimReader(
        this IServiceCollection services, string cosmosEndpoint, TokenCredential credential)
    {
        // Same JSON format as module 1 writes: camelCase names, enums as text.
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter() },
            },
        });

        var container = cosmos.GetContainer("claimscopilot", "claims");
        return services.AddSingleton<IClaimReader>(new CosmosClaimReader(container));
    }
}
