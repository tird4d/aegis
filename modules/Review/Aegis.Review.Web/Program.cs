using Aegis.Agent.Client;
using Aegis.Contracts.Json;
using Aegis.Extraction.Client;
using Aegis.Intake.Client;
using Aegis.Privacy.Client;
using Aegis.Reading.Client;
using Aegis.Review.Handlers;
using Aegis.Review.Ports;
using Aegis.Review.Web.Adapters;
using Aegis.Review.Web.Components;
using Azure.Identity;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.Azure.Cosmos;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

// German formats for dates and amounts in the UI (4.162,92 €). Stored JSON is not affected.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = new("de-DE");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = new("de-DE");

// Blazor Server: components run on the server, the browser gets HTML updates over SignalR.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Telemetry: OpenTelemetry → the shared Application Insights (spec 03, I.16), like the Functions hosts.
// The connection string is not in the repo: locally from user secrets, on Azure from an app setting.
// The distro also records incoming page requests and outgoing HTTP calls; the call to module 1 carries
// the trace id, so form submit and Intake show up as ONE trace.
if (builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"] is { Length: > 0 } appInsights)
{
    AppContext.SetSwitch("Azure.Experimental.EnableActivitySource", true); // Cosmos calls as dependencies
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("aegis-review"))  // name in Application Insights
        .WithTracing(tracing => tracing.AddSource("Azure.*"))
        .UseAzureMonitor(options => options.ConnectionString = appInsights);
    builder.Services.Configure<OpenTelemetryLoggerOptions>(options => options.IncludeScopes = true);
}

// One identity for all Azure calls, no keys (1.8).
var credential = new DefaultAzureCredential();
string Setting(string name) =>
    builder.Configuration[name] ?? throw new InvalidOperationException($"Setting '{name}' is missing.");

// The windows of modules 1 to 5 (D.9). The vault window only here (7.3).
builder.Services.AddClaimReader(Setting("CosmosEndpoint"), credential);
builder.Services.AddReadResults(Setting("CosmosEndpoint"), Setting("BlobEndpoint"), credential);
builder.Services.AddExtractionResults(Setting("CosmosEndpoint"), credential);
builder.Services.AddAgentResults(Setting("CosmosEndpoint"), credential);
builder.Services.AddPiiVaultReader(Setting("CosmosEndpoint"), credential);

// Own data: Cosmos "decisions".
var cosmos = new CosmosClient(Setting("CosmosEndpoint"), credential, new CosmosClientOptions
{
    UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
});
builder.Services.AddSingleton<IDecisionStore>(new CosmosDecisionStore(cosmos.GetContainer("claimscopilot", "decisions")));
builder.Services.AddTransient<ReviewQueries>();
builder.Services.AddTransient<DecideClaimHandler>();

// The customer form calls the HTTP door of module 1.
builder.Services.AddHttpClient<IntakeApi>(http =>
{
    http.BaseAddress = new Uri(Setting("IntakeUrl"));
    // Temporary until T8.6 (Entra token): Intake on Azure wants its function key. Set only on Azure,
    // as a Container App secret; locally there is no key and Intake runs without one.
    if (builder.Configuration["IntakeFunctionKey"] is { Length: > 0 } key)
        http.DefaultRequestHeaders.Add("x-functions-key", key);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
