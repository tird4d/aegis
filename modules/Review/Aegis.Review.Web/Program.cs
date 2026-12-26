using Aegis.Contracts;
using System.Text.Json;
using Aegis.Agent.Client;
using Aegis.Contracts.Json;
using Aegis.Evaluation.Handlers;
using Aegis.Extraction.Client;
using Aegis.Intake.Client;
using Aegis.Privacy.Client;
using Aegis.Reading.Client;
using Aegis.Review.Handlers;
using Aegis.Review.Models;
using Aegis.Review.Ports;
using Aegis.Review.Web.Adapters;
using Aegis.Review.Web.Components;
using Azure.Identity;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Aegis.Contracts.Readers;
using Aegis.Review.Rules;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Azure.Cosmos;
using MudBlazor.Services;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

// German formats for dates and amounts in the UI (4.162,92 €). Stored JSON is not affected.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = new("de-DE");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = new("de-DE");

// Blazor Server: components run on the server, the browser gets HTML updates over SignalR.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();   // UI components of the panel (spec 10, decision H)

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
builder.Services.AddClaimList(Setting("CosmosEndpoint"), credential);         // all claims, only for the queue
builder.Services.AddClaimFileReader(Setting("BlobEndpoint"), credential);   // original files, only here
builder.Services.AddReadResults(Setting("CosmosEndpoint"), Setting("BlobEndpoint"), credential);
builder.Services.AddExtractionResults(Setting("CosmosEndpoint"), credential);
builder.Services.AddAgentResults(Setting("CosmosEndpoint"), credential);
builder.Services.AddPiiVaultReader(Setting("CosmosEndpoint"), credential);

// Own data: Cosmos "decisions".
var cosmos = new CosmosClient(Setting("CosmosEndpoint"), credential, new CosmosClientOptions
{
    UseSystemTextJsonSerializerWithOptions = AegisJson.Options,
});
builder.Services.AddSingleton<IDecisionStore>(new CosmosDecisionStore(cosmos.GetContainer(CosmosNames.Database, "decisions")));
builder.Services.AddTransient<ReviewQueries>();
builder.Services.AddTransient<DecideClaimHandler>();

// Demo only: two test customers instead of a login (spec 09).
builder.Services.AddSingleton<IReadOnlyList<Customer>>(JsonSerializer.Deserialize<List<Customer>>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "demo-customers.json")), AegisJson.Options)!);

// Page /evaluation (spec 11): reads the saved runs, never starts one here. Locally it reads the folder of the
// repo, so a new run is visible after a reload; on Azure the copy in the image.
builder.Services.AddSingleton(new EvalFiles(Path.Combine(builder.Environment.ContentRootPath, Setting("EvalFolder"))));

// The customer form calls the HTTP door of module 1.
builder.Services.AddHttpClient<IntakeApi>(http =>
{
    http.BaseAddress = new Uri(Setting("IntakeUrl"));
    // Temporary until T8.6 (Entra token): Intake on Azure wants its function key. Set only on Azure,
    // as a Container App secret; locally there is no key and Intake runs without one.
    if (builder.Configuration["IntakeFunctionKey"] is { Length: > 0 } key)
        http.DefaultRequestHeaders.Add("x-functions-key", key);
});

// Login of the claims handlers (decision 7.8): names from appsettings.json, passwords from user secrets (local)
// or Container App secrets (Azure). The cookie holds the name; pages with [Authorize] need it.
builder.Services.Configure<List<LoginUser>>(builder.Configuration.GetSection("Users"));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/login";
    options.ReturnUrlParameter = "returnUrl";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);   // one working day
    if (!builder.Environment.IsDevelopment())
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;   // only over HTTPS
});
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();   // components can ask who is signed in

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();   // who is it? (reads the cookie)
app.UseAuthorization();    // may they open this page? ([Authorize], RequireAuthorization)
app.UseAntiforgery();
app.MapStaticAssets();

// Document preview (spec 10, decision I): the browser asks this app, this app reads the private Blob.
// No file name in the answer, so the browser shows the file instead of downloading it.
// Shows personal data, so it needs the login too: it is an own address, not part of the page.
app.MapGet("/review/{claimId:guid}/files/{fileId}", async (Guid claimId, string fileId, IClaimFileReader files, HttpContext http) =>
{
    if (await files.OpenAsync(claimId, fileId) is not { } file)
        return Results.NotFound();
    http.Response.Headers.XContentTypeOptions = "nosniff";      // the browser must not guess another type
    http.Response.Headers.CacheControl = "private, no-store";   // personal data stays out of caches
    return Results.Stream(file.Content, file.ContentType);
}).RequireAuthorization();

app.MapPost("/logout", async (HttpContext http) =>
{
    await http.SignOutAsync();
    return Results.LocalRedirect("/");
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
