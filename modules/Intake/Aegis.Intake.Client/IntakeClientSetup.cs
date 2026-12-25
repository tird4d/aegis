using Aegis.Contracts.Json;
using Aegis.Contracts.Readers;
using Azure.Core;
using Azure.Storage.Blobs;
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
        // The same JSON format as module 1 writes (camelCase, enums as text).
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
        });

        var container = cosmos.GetContainer("claimscopilot", "claims");
        return services.AddSingleton<IClaimReader>(new CosmosClaimReader(container));
    }

    // The original files, only for module 7. Needs AddClaimReader too.
    public static IServiceCollection AddClaimFileReader(
        this IServiceCollection services, string blobEndpoint, TokenCredential credential)
    {
        var blobs = new BlobServiceClient(new Uri(blobEndpoint), credential);
        return services.AddSingleton<IClaimFileReader>(p => new BlobClaimFileReader(p.GetRequiredService<IClaimReader>(), blobs));
    }
}
