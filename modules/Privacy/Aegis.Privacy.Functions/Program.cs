using Aegis.Contracts;
using Aegis.Contracts.Tracing;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
using Aegis.Contracts.Json;
using Aegis.Intake.Client;
using Aegis.Privacy.Functions.Adapters;
using Aegis.Privacy.Handlers;
using Aegis.Privacy.Ports;
using Aegis.Reading.Client;
using Azure.AI.TextAnalytics;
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
var cosmos = new CosmosClient(Setting("CosmosEndpoint"), credential, new CosmosClientOptions
{
    // The same JSON format everywhere (camelCase, enums as text).
    UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
});
builder.Services.AddSingleton(new BlobServiceClient(new Uri(Setting("BlobEndpoint")), credential));
builder.Services.AddSingleton(new TextAnalyticsClient(new Uri(Setting("AiEndpoint")), credential));

// The windows of module 1 and module 2 (D.9).
builder.Services.AddClaimReader(Setting("CosmosEndpoint"), credential);
builder.Services.AddReadResults(Setting("CosmosEndpoint"), Setting("BlobEndpoint"), credential);

// Wiring: which adapter implements which port. Two Cosmos containers, so we pass each one by hand.
builder.Services.AddSingleton<IPiiDetector, LanguagePiiDetector>();
builder.Services.AddSingleton<ISafeStore, BlobSafeStore>();
builder.Services.AddSingleton<IContextStore>(new CosmosContextStore(cosmos.GetContainer(CosmosNames.Database, "contexts")));
builder.Services.AddSingleton<IVaultStore>(new CosmosVaultStore(cosmos.GetContainer(CosmosNames.Database, "pii-vault")));
builder.Services.AddTransient<RedactClaimHandler>();

builder.Build().Run();
