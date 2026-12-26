using Aegis.Contracts;
using Aegis.Contracts.Tracing;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
using Aegis.Contracts.Models;
using System.ClientModel.Primitives;
using Aegis.Contracts.Json;
using Aegis.Agent.Functions.Adapters;
using Aegis.Agent.Handlers;
using Aegis.Agent.Ports;
using Aegis.Agent.Rules;
using Aegis.Extraction.Client;
using Aegis.Intake.Client;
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
using Aegis.Tools;
using Aegis.Tools.Ports;

var builder = FunctionsApplication.CreateBuilder(args);

// Telemetry: OpenTelemetry (open standard), exported to the shared Application Insights (spec 03, I.16).
// Azure SDK calls (Blob, Cosmos, queues, AI services) become "dependencies" with their duration.
AppContext.SetSwitch("Azure.Experimental.EnableActivitySource", true);
builder.Services.AddOpenTelemetry()
    .UseFunctionsWorkerDefaults()                                     // one trace per function run
    .WithTracing(tracing => tracing
        .AddSource("Azure.*")
        .AddSource(ClaimTrace.SourceName)                             // the claim's trace across modules (I.14)
        .AddSource("Aegis.Llm"))
    .UseAzureMonitorExporter();                                       // reads APPLICATIONINSIGHTS_CONNECTION_STRING
// Log scopes (ClaimId, CorrelationId) become fields of every log line inside the scope.
builder.Services.Configure<OpenTelemetryLoggerOptions>(options => options.IncludeScopes = true);
// ASP.NET Core writes several lines per request; only its warnings are interesting.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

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
// UseOpenTelemetry: every model call becomes a span with model name and token counts (cost per claim).
// Prompt and answer text are NOT recorded (EnableSensitiveData stays false), only numbers.
builder.Services.AddSingleton(openAi.GetChatClient(Setting("ModelDeployment")).AsIChatClient()
    .AsBuilder()
    .UseOpenTelemetry(sourceName: "Aegis.Llm")
    .Build());

// The windows of modules 1–4 (D.9): the agent reads other modules' data only through them.
builder.Services.AddClaimReader(Setting("CosmosEndpoint"), credential);
builder.Services.AddReadResults(Setting("CosmosEndpoint"), Setting("BlobEndpoint"), credential);
builder.Services.AddRedactedResults(Setting("CosmosEndpoint"), Setting("BlobEndpoint"), credential);
builder.Services.AddExtractionResults(Setting("CosmosEndpoint"), credential);

// Own data: "agent-runs" (module 5) and "policies" (module 6), same JSON format everywhere.
var cosmos = new CosmosClient(Setting("CosmosEndpoint"), credential, new CosmosClientOptions
{
    UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
});

// Wiring: which adapter implements which port. Tools and guardrail rules come from one list each.
builder.Services.AddSingleton<IPolicySource>(new CosmosPolicySource(cosmos.GetContainer(CosmosNames.Database, "policies")));
builder.Services.AddSingleton<IAgentRunStore>(new CosmosAgentRunStore(cosmos.GetContainer(CosmosNames.Database, "agent-runs")));
builder.Services.AddSingleton<IClaimAgent, MafClaimAgent>();
builder.Services.AddSingleton(ToolCatalog.Tools());
builder.Services.AddSingleton(Guardrail.All());
builder.Services.AddTransient<ClaimContextLoader>();
builder.Services.AddTransient<RunAgentHandler>();

builder.Build().Run();
