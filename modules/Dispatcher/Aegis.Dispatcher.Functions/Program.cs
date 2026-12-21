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

// Application Insights: logs of this worker go to the shared Application Insights (spec 03).
builder.Services.AddApplicationInsightsTelemetryWorkerService().ConfigureFunctionsApplicationInsights();
// By default only warnings go to Application Insights; we want our information logs too.
builder.Logging.Services.Configure<LoggerFilterOptions>(options =>
    options.Rules.Remove(options.Rules.First(r =>
        r.ProviderName == "Microsoft.Extensions.Logging.ApplicationInsights.ApplicationInsightsLoggerProvider")));

// Read trigger data (the Change Feed documents) with our JSON format: camelCase, enums as text.
builder.Services.Configure<WorkerOptions>(options => options.Serializer = new JsonObjectSerializer(AegisJson.Options));

var credential = new DefaultAzureCredential();
var queueEndpoint = builder.Configuration["QueueEndpoint"]
    ?? throw new InvalidOperationException("Setting 'QueueEndpoint' is missing.");

builder.Services.AddSingleton(new QueueServiceClient(new Uri(queueEndpoint), credential));
builder.Services.AddSingleton<IQueueSender, StorageQueueSender>();
builder.Services.AddTransient<DispatchHandler>();

builder.Build().Run();
