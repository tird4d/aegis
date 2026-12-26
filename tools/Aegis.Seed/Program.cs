using Aegis.Contracts;
using System.Text.Json;
using Aegis.Contracts.Json;
using Aegis.Tools.Models;
using Azure.Identity;
using Microsoft.Azure.Cosmos;

// Writes the fictional policies into the Cosmos container "policies". Upsert: running it twice is harmless.
var file = args.Length > 0 ? args[0] : Path.Combine("testdata", "policies.json");
var endpoint = Environment.GetEnvironmentVariable("COSMOS_ENDPOINT") ?? "https://cosmos-aegis-emux32.documents.azure.com:443/";

// Same JSON format as everywhere: the file is read with the record Policy, so a typo in a field fails here.
var policies = JsonSerializer.Deserialize<List<Policy>>(File.ReadAllText(file), AegisJson.Options)
    ?? throw new InvalidOperationException($"No policies in {file}.");

Environment.SetEnvironmentVariable("AZURE_TOKEN_CREDENTIALS", "dev");
using var cosmos = new CosmosClient(endpoint, new DefaultAzureCredential(),
    new CosmosClientOptions { UseSystemTextJsonSerializerWithOptions = AegisJson.Options });
var container = cosmos.GetContainer(CosmosNames.Database, "policies");

foreach (var policy in policies)
{
    await container.UpsertItemAsync(policy, new PartitionKey(policy.PolicyNumber));
    Console.WriteLine($"{policy.PolicyNumber}: {string.Join(", ", policy.CoveredPerils)}, {policy.ValidFrom}–{policy.ValidTo}");
}
