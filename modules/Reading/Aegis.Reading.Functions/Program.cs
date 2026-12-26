using Aegis.Contracts;
using Aegis.Contracts.Tracing;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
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

// Telemetry: OpenTelemetry (open standard), exported to the shared Application Insights (spec 03, I.16).
// Azure SDK calls (Blob, Cosmos, queues, AI services) become "dependencies" with their duration.
AppContext.SetSwitch("Azure.Experimental.EnableActivitySource", true);
builder.Services.AddOpenTelemetry()
    .UseFunctionsWorkerDefaults()                                     // one trace per function run
    .WithTracing(tracing => tracing
        .AddSource("Azure.*")
        .AddSource(ClaimTrace.SourceName))                            // the claim's trace across modules (I.14)
    .UseAzureMonitorExporter();                                       // reads APPLICATIONINSIGHTS_CONNECTION_STRING
// Log scopes (ClaimId, CorrelationId) become fields of every log line inside the scope.
builder.Services.Configure<OpenTelemetryLoggerOptions>(options => options.IncludeScopes = true);
// ASP.NET Core writes several lines per request; only its warnings are interesting.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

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
    .GetContainer(CosmosNames.Database, "documents"));

builder.Services.AddSingleton(new ContentUnderstandingClient(new Uri(Setting("AiEndpoint")), credential));

// The window of module 1 (D.9): module 2 reads claims only through IClaimReader.
builder.Services.AddClaimReader(Setting("CosmosEndpoint"), credential);

// Wiring: which adapter implements which port.
builder.Services.AddSingleton<ILayoutAnalyzer, ContentUnderstandingAnalyzer>();
builder.Services.AddSingleton<IReadStore, BlobReadStore>();
builder.Services.AddSingleton<IDocumentStore, CosmosDocumentStore>();
builder.Services.AddTransient<ReadDocumentsHandler>();

builder.Build().Run();
