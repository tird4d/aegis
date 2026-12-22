using System.ClientModel.Primitives;
using Aegis.Contracts.Json;
using Aegis.Extraction.Functions.Adapters;
using Aegis.Extraction.Handlers;
using Aegis.Extraction.Ports;
using Aegis.Privacy.Client;
using Aegis.Reading.Client;
using Azure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenAI;

var builder = FunctionsApplication.CreateBuilder(args);

// Application Insights: logs of this worker go to the shared Application Insights (spec 03).
builder.Services.AddApplicationInsightsTelemetryWorkerService().ConfigureFunctionsApplicationInsights();
// By default only warnings go to Application Insights; we want our information logs too.
builder.Logging.Services.Configure<LoggerFilterOptions>(options =>
    options.Rules.Remove(options.Rules.First(r =>
        r.ProviderName == "Microsoft.Extensions.Logging.ApplicationInsights.ApplicationInsightsLoggerProvider")));

// One identity for all Azure calls, no keys (1.8).
var credential = new DefaultAzureCredential();

string Setting(string name) =>
    builder.Configuration[name] ?? throw new InvalidOperationException($"Setting '{name}' is missing.");

// The model: OpenAI SDK on the "v1" endpoint of our Foundry resource, with an Entra token instead of a key.
// The constructor with a token policy is still marked experimental in the SDK.
#pragma warning disable OPENAI001
var openAi = new OpenAIClient(
    new BearerTokenPolicy(credential, "https://cognitiveservices.azure.com/.default"),
    new OpenAIClientOptions { Endpoint = new Uri(new Uri(Setting("AiEndpoint")), "openai/v1/") });
#pragma warning restore OPENAI001
builder.Services.AddSingleton(openAi.GetChatClient(Setting("ModelDeployment")).AsIChatClient());

// The windows of module 3 (safe results) and module 2 (only to count photos) (D.9).
builder.Services.AddRedactedResults(Setting("CosmosEndpoint"), Setting("BlobEndpoint"), credential);
builder.Services.AddReadResults(Setting("CosmosEndpoint"), Setting("BlobEndpoint"), credential);

// Own data: Cosmos "extractions" (same JSON format everywhere).
var cosmos = new CosmosClient(Setting("CosmosEndpoint"), credential, new CosmosClientOptions
{
    UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
});

// Wiring: which adapter implements which port.
builder.Services.AddSingleton<ILlmClient, ChatLlmClient>();
builder.Services.AddSingleton<IExtractionStore>(new CosmosExtractionStore(cosmos.GetContainer("claimscopilot", "extractions")));
builder.Services.AddTransient<ExtractFactsHandler>();

builder.Build().Run();
