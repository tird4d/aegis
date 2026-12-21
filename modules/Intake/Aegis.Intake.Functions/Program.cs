using Aegis.Contracts.Json;
using Aegis.Intake.Functions.Adapters;
using Aegis.Intake.Handlers;
using Aegis.Intake.Ports;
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

builder.ConfigureFunctionsWebApplication();

// Application Insights: logs of this worker go to the shared Application Insights (spec 03).
builder.Services.AddApplicationInsightsTelemetryWorkerService().ConfigureFunctionsApplicationInsights();
// By default only warnings go to Application Insights; we want our information logs too.
builder.Logging.Services.Configure<LoggerFilterOptions>(options =>
    options.Rules.Remove(options.Rules.First(r =>
        r.ProviderName == "Microsoft.Extensions.Logging.ApplicationInsights.ApplicationInsightsLoggerProvider")));

// One identity for all Azure calls, no keys (1.8).
// Locally: your `az login`. On Azure: the Function App's managed identity.
var credential = new DefaultAzureCredential();

var blobEndpoint = builder.Configuration["BlobEndpoint"]
    ?? throw new InvalidOperationException("Setting 'BlobEndpoint' is missing.");
var cosmosEndpoint = builder.Configuration["CosmosEndpoint"]
    ?? throw new InvalidOperationException("Setting 'CosmosEndpoint' is missing.");

// Azure SDK clients are made once and shared (Singleton): they are thread-safe and keep connections open.
builder.Services.AddSingleton(new BlobServiceClient(new Uri(blobEndpoint), credential)
    .GetBlobContainerClient("claims"));

builder.Services.AddSingleton(new CosmosClient(cosmosEndpoint, credential, new CosmosClientOptions
    {
        // The same JSON format everywhere (camelCase, enums as text).
        UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
    })
    .GetContainer("claimscopilot", "claims"));

// Wiring: which class implements which port. Only these two lines changed from T1.6.
builder.Services.AddSingleton<IFileStore, BlobFileStore>();
builder.Services.AddSingleton<IClaimStore, CosmosClaimStore>();
builder.Services.AddTransient<SubmitClaimHandler>();

builder.Build().Run();