using Aegis.Contracts;
using Aegis.Contracts.Json;
using Aegis.Intake.Functions.Adapters;
using Aegis.Intake.Handlers;
using Aegis.Intake.Ports;
using Azure.Identity;
using Azure.Monitor.OpenTelemetry.Exporter;
using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
using Microsoft.Extensions.Logging;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Telemetry: OpenTelemetry (open standard), exported to the shared Application Insights (spec 03, I.16).
// Azure SDK calls (Blob, Cosmos, queues, AI services) become "dependencies" with their duration.
AppContext.SetSwitch("Azure.Experimental.EnableActivitySource", true);
builder.Services.AddOpenTelemetry()
    .UseFunctionsWorkerDefaults()                                     // one trace per function run
    .WithTracing(tracing => tracing
        .AddSource("Azure.*"))
    .UseAzureMonitorExporter();                                       // reads APPLICATIONINSIGHTS_CONNECTION_STRING
// Log scopes (ClaimId, CorrelationId) become fields of every log line inside the scope.
builder.Services.Configure<OpenTelemetryLoggerOptions>(options => options.IncludeScopes = true);
// ASP.NET Core writes several lines per request; only its warnings are interesting.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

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
    .GetContainer(CosmosNames.Database, "claims"));

// Wiring: which class implements which port. Only these two lines changed from T1.6.
builder.Services.AddSingleton<IFileStore, BlobFileStore>();
builder.Services.AddSingleton<IClaimStore, CosmosClaimStore>();
builder.Services.AddTransient<SubmitClaimHandler>();

builder.Build().Run();