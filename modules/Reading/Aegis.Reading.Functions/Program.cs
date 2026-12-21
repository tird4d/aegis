using Aegis.Contracts.Json;
using Aegis.Intake.Client;
using Aegis.Reading.Functions.Adapters;
using Aegis.Reading.Handlers;
using Aegis.Reading.Ports;
using Azure.AI.ContentUnderstanding;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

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

// Azure SDK clients: made once and shared (Singleton).
builder.Services.AddSingleton(new BlobServiceClient(new Uri(Setting("BlobEndpoint")), credential));

builder.Services.AddSingleton(new CosmosClient(Setting("CosmosEndpoint"), credential, new CosmosClientOptions
    {
        // The same JSON format everywhere (camelCase, enums as text).
        UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
    })
    .GetContainer("claimscopilot", "documents"));

builder.Services.AddSingleton(new ContentUnderstandingClient(new Uri(Setting("AiEndpoint")), credential));

// The window of module 1 (D.9): module 2 reads claims only through IClaimReader.
builder.Services.AddClaimReader(Setting("CosmosEndpoint"), credential);

// Wiring: which adapter implements which port.
builder.Services.AddSingleton<ILayoutAnalyzer, ContentUnderstandingAnalyzer>();
builder.Services.AddSingleton<IReadStore, BlobReadStore>();
builder.Services.AddSingleton<IDocumentStore, CosmosDocumentStore>();
builder.Services.AddTransient<ReadDocumentsHandler>();

builder.Build().Run();
