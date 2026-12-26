using Aegis.Contracts;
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
        return services.AddSingleton<IClaimReader>(new CosmosClaimReader(Claims(cosmosEndpoint, credential)));
    }

    // The list of all claims, only for the work queue of module 7.
    public static IServiceCollection AddClaimList(
        this IServiceCollection services, string cosmosEndpoint, TokenCredential credential)
    {
        return services.AddSingleton<IClaimList>(new CosmosClaimList(Claims(cosmosEndpoint, credential)));
    }

    private static Container Claims(string cosmosEndpoint, TokenCredential credential)
    {
        // The same JSON format as module 1 writes (camelCase, enums as text).
        var cosmos = new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
        {
            UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
        });
        return cosmos.GetContainer(CosmosNames.Database, "claims");
    }

    // The original files, only for module 7. Needs AddClaimReader too.
    public static IServiceCollection AddClaimFileReader(
        this IServiceCollection services, string blobEndpoint, TokenCredential credential)
    {
        var blobs = new BlobServiceClient(new Uri(blobEndpoint), credential);
        return services.AddSingleton<IClaimFileReader>(p => new BlobClaimFileReader(p.GetRequiredService<IClaimReader>(), blobs));
    }
}
