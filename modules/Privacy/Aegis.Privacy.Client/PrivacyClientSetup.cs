using Aegis.Contracts;
using Aegis.Contracts.Json;
using Aegis.Contracts.Readers;
using Azure.Core;
using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;

namespace Aegis.Privacy.Client;

// The only public entry of this project. A reader module calls it once in its Program.cs:
//     builder.Services.AddRedactedResults(cosmosEndpoint, blobEndpoint, credential);
// Where and how module 3 stores its results stays in here.
public static class PrivacyClientSetup
{
    public static IServiceCollection AddRedactedResults(
        this IServiceCollection services, string cosmosEndpoint, string blobEndpoint, TokenCredential credential)
    {
        // The same JSON format as module 3 writes (camelCase, enums as text).
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
        });

        var contexts = cosmos.GetContainer(CosmosNames.Database, "contexts");
        var blobs = new BlobServiceClient(new Uri(blobEndpoint), credential);

        return services.AddSingleton<IRedactedResults>(new CosmosBlobRedactedResults(contexts, blobs));
    }

    // The vault window: only module 7 calls this (7.3). Separate method, so no other host gets it by accident.
    public static IServiceCollection AddPiiVaultReader(
        this IServiceCollection services, string cosmosEndpoint, TokenCredential credential)
    {
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
        });

        var vault = cosmos.GetContainer(CosmosNames.Database, "pii-vault");
        return services.AddSingleton<IPiiVaultReader>(new CosmosPiiVaultReader(vault));
    }
}
