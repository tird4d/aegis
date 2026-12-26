using Aegis.Contracts;
using Aegis.Contracts.Json;
using Aegis.Contracts.Readers;
using Azure.Core;
using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;

namespace Aegis.Reading.Client;

// The only public entry of this project. A reader module calls it once in its Program.cs:
//     builder.Services.AddReadResults(cosmosEndpoint, blobEndpoint, credential);
// Where and how module 2 stores its results (containers, JSON format) stays in here.
public static class ReadingClientSetup
{
    public static IServiceCollection AddReadResults(
        this IServiceCollection services, string cosmosEndpoint, string blobEndpoint, TokenCredential credential)
    {
        // The same JSON format as module 2 writes (camelCase, enums as text).
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
        });

        var documents = cosmos.GetContainer(CosmosNames.Database, "documents");
        var blobs = new BlobServiceClient(new Uri(blobEndpoint), credential);

        return services.AddSingleton<IReadResults>(new CosmosBlobReadResults(documents, blobs));
    }
}
