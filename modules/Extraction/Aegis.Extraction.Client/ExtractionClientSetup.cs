using Aegis.Contracts;
using Aegis.Contracts.Json;
using Aegis.Contracts.Readers;
using Azure.Core;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;

namespace Aegis.Extraction.Client;

// The only public entry of this project. A reader module calls it once in its Program.cs:
//     builder.Services.AddExtractionResults(cosmosEndpoint, credential);
public static class ExtractionClientSetup
{
    public static IServiceCollection AddExtractionResults(
        this IServiceCollection services, string cosmosEndpoint, TokenCredential credential)
    {
        // The same JSON format as module 4 writes (camelCase, enums as text).
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
        });

        var extractions = cosmos.GetContainer(CosmosNames.Database, "extractions");
        return services.AddSingleton<IExtractionResults>(new CosmosExtractionResults(extractions));
    }
}
