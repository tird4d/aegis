using Aegis.Contracts.Tracing;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
using Aegis.Contracts.Json;
using Aegis.Dispatcher.Functions.Adapters;
using Aegis.Dispatcher.Handlers;
using Aegis.Dispatcher.Ports;
using Azure.Core.Serialization;
using Azure.Identity;
using Azure.Storage.Queues;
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

// Read trigger data (the Change Feed documents) with our JSON format: camelCase, enums as text.
builder.Services.Configure<WorkerOptions>(options => options.Serializer = new JsonObjectSerializer(AegisJson.Options));

var credential = new DefaultAzureCredential();
var queueEndpoint = builder.Configuration["QueueEndpoint"]
    ?? throw new InvalidOperationException("Setting 'QueueEndpoint' is missing.");

builder.Services.AddSingleton(new QueueServiceClient(new Uri(queueEndpoint), credential));
builder.Services.AddSingleton<IQueueSender, StorageQueueSender>();
builder.Services.AddTransient<DispatchHandler>();

builder.Build().Run();
