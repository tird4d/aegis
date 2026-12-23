using Aegis.Agent.Client;
using Aegis.Contracts.Json;
using Aegis.Extraction.Client;
using Aegis.Intake.Client;
using Aegis.Privacy.Client;
using Aegis.Review.Handlers;
using Aegis.Review.Ports;
using Aegis.Review.Web.Adapters;
using Aegis.Review.Web.Components;
using Azure.Identity;
using Microsoft.Azure.Cosmos;

var builder = WebApplication.CreateBuilder(args);

// German formats for dates and amounts in the UI (4.162,92 €). Stored JSON is not affected.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = new("de-DE");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = new("de-DE");

// Blazor Server: components run on the server, the browser gets HTML updates over SignalR.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// One identity for all Azure calls, no keys (1.8).
var credential = new DefaultAzureCredential();
string Setting(string name) =>
    builder.Configuration[name] ?? throw new InvalidOperationException($"Setting '{name}' is missing.");

// The windows of modules 1, 3, 4, 5 (D.9). The vault window only here (7.3).
builder.Services.AddClaimReader(Setting("CosmosEndpoint"), credential);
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
builder.Services.AddHttpClient<IntakeApi>(http => http.BaseAddress = new Uri(Setting("IntakeUrl")));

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
