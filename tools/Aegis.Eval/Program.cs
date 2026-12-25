using System.ClientModel.Primitives;
using System.Diagnostics;
using System.Text.Json;
using Aegis.Agent.Functions.Adapters;
using Aegis.Contracts.Json;
using Aegis.Eval.Runners;
using Aegis.Evaluation.Handlers;
using Aegis.Evaluation.Models;
using Aegis.Evaluation.Ports;
using Aegis.Evaluation.Rules;
using Aegis.Extraction.Functions.Adapters;
using Aegis.Privacy.Functions.Adapters;
using Aegis.Reading.Functions.Adapters;
using Aegis.Tools.Models;
using Azure.AI.ContentUnderstanding;
using Azure.AI.TextAnalytics;
using Azure.Identity;
using Microsoft.Extensions.AI;
using OpenAI;
using AgentPrompts = Aegis.Agent.Rules.PromptLibrary;
using ExtractionPrompts = Aegis.Extraction.Rules.PromptLibrary;

// Run from the repo root (needs az login):
//   dotnet run --project tools/Aegis.Eval -- --list                       show the cases, no model call
//   dotnet run --project tools/Aegis.Eval -- --only facts-02              one case
//   dotnet run --project tools/Aegis.Eval -- --group attacks              one group
//   dotnet run --project tools/Aegis.Eval -- --save "What" --why "Why"    all cases, saved in the history
//   dotnet run --project tools/Aegis.Eval -- --conclude "Text" --keep yes|no   our conclusion, added to the last saved run
//   ... --holdout                                                         also the cases kept apart (first and last run only)
string? Option(string name) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;

if (!Directory.Exists("testdata/eval"))
    return Fail("Please start from the root of the repo.");

var files = new EvalFiles("testdata/eval");
if (Option("--conclude") is { } conclusion)
{
    if (files.LoadRuns().LastOrDefault() is not { } latest)
        return Fail("No saved run yet.");
    if (Option("--keep") is not ("yes" or "no"))
        return Fail("--conclude needs --keep yes or --keep no.");
    Console.WriteLine($"Saved: {files.SaveRun(latest with { Conclusion = conclusion, Kept = Option("--keep") == "yes" })}");
    return 0;
}

var (only, group, save) = (Option("--only"), Option("--group"), Option("--save"));
var holdout = args.Contains("--holdout");
var cases = files.LoadCases()
    .Where(c => only is null ? (holdout || !c.Holdout) : c.Id == only)
    .Where(c => group is null || c.Group == group)
    .ToList();

if (cases.Count == 0)
    return Fail("No case fits.");
if (save is not null && (only is not null || group is not null))
    return Fail("--save needs all groups, otherwise runs cannot be compared.");
if (save is not null && Option("--why") is null)
    return Fail("--save needs --why: a result without its reason is no documentation.");
// Tested code = committed code. Otherwise nobody can find out later what exactly was measured.
if (save is not null && Git("status --porcelain -- modules tools testdata/policies.json testdata/eval :!testdata/eval/runs :!testdata/eval/RESULTS.md").Length > 0)
    return Fail("--save needs a clean git state. Please commit the change first (a change that does not help is reverted later, its run stays).");
if (args.Contains("--list"))
{
    foreach (var c in cases)
        Console.WriteLine($"{c.Id,-18} {(c.Holdout ? "H" : " ")} {c.Title}\n{"",21}{c.Expected.ToString().ReplaceLineEndings("").Replace("  ", "")}");
    return 0;
}

// The same clients as in the Functions hosts, with the login of the developer (no keys, 1.8).
var endpoint = new Uri(Environment.GetEnvironmentVariable("AiEndpoint")
    ?? throw new InvalidOperationException("Environment variable 'AiEndpoint' is missing (see tools/Aegis.Eval/README.md)."));
var deployment = Environment.GetEnvironmentVariable("ModelDeployment") ?? "gpt-5.4-mini";
var credential = new AzureCliCredential();
#pragma warning disable OPENAI001 // the constructor with a token policy is still marked experimental in the SDK
var chat = new OpenAIClient(new BearerTokenPolicy(credential, "https://cognitiveservices.azure.com/.default"),
    new OpenAIClientOptions { Endpoint = new Uri(endpoint, "openai/v1/") }).GetChatClient(deployment).AsIChatClient();
#pragma warning restore OPENAI001

var policies = JsonSerializer.Deserialize<List<Policy>>(File.ReadAllText("testdata/policies.json"), AegisJson.Options)!;
var llm = new ChatLlmClient(chat);
var agent = new MafClaimAgent(chat);
IGroupRunner[] runners =
[
    new OcrRunner(new ContentUnderstandingAnalyzer(new ContentUnderstandingClient(endpoint, credential)), "testdata"),
    new PrivacyRunner(new LanguagePiiDetector(new TextAnalyticsClient(endpoint, credential))),
    new FactsRunner(llm),
    new RecommendationRunner(agent, policies),
    new AttackRunner(llm, agent, policies),
];
var prompts = new[] { "classify", "invoice", "receipt", "police_report" }.Select(ExtractionPrompts.Get).Select(p => new PromptText(p.Version, p.Text))
    .Append(new PromptText(AgentPrompts.Get("agent").Version, AgentPrompts.Get("agent").Text)).ToList();

var run = await new RunCasesHandler(runners, TimeSpan.FromSeconds(60)).RunAsync(cases, save ?? "", Option("--why") ?? "", prompts, result =>
    Console.WriteLine(result.Holdout && only is null ? "     (holdout case)" : $"{(result.Passed ? "ok  " : "FAIL")} {result.Id,-18} {result.Attempts.Count(a => a.Ok)} of {result.Attempts.Count}"));

// Single errors of holdout cases stay hidden: who has seen them would tune the prompt to them (spec 11, C).
Console.WriteLine();
foreach (var result in run.Cases.Where(c => !c.Passed && (!c.Holdout || only is not null)))
    foreach (var line in result.Attempts.SelectMany(a => a.Error is { } e ? [$"technical: {e}"] : a.Checks.Where(c => !c.Ok).Select(c => $"{c.Name}: expected {c.Expected}, got {c.Actual}")).Distinct())
        Console.WriteLine($"{result.Id}: {line}");
if (only is not null)
    foreach (var text in run.Cases.SelectMany(c => c.Attempts).Select(a => a.Explanation).OfType<string>())
        Console.WriteLine($"  the model says: {text}");

Console.WriteLine();
foreach (var part in run.Cases.GroupBy(c => c.Holdout))
    Console.WriteLine($"{(part.Key ? "holdout" : "normal ")}  " + string.Join("   ", RunSummary.Scores(part).Select(s => $"{s.Group} {s.Passed} of {s.Total}")));
Console.WriteLine($"tokens   {run.InputTokens} in, {run.OutputTokens} out");

run = run with { Model = deployment, Commit = Git("rev-parse --short HEAD") };
if (files.LoadRuns().LastOrDefault() is { } last)
{
    var diff = RunSummary.Compare(last, run with { Cases = run.Cases.Where(c => !c.Holdout).ToList() });
    Console.WriteLine($"compared with {last.Id}: {diff.Before} → {diff.After} of {diff.Common}. Better: {string.Join(", ", diff.Better)}. Worse: {string.Join(", ", diff.Worse)}.");
}

if (save is null)
    return 0;
if (run.Cases.Any(c => c.Attempts.Any(a => a.Error is not null)))
    return Fail("Not saved: technical errors would look like wrong answers. Please run again.");
Console.WriteLine($"Saved: {files.SaveRun(run)} and testdata/eval/RESULTS.md");
return 0;

static string Git(string arguments)
{
    using var git = Process.Start(new ProcessStartInfo("git", arguments) { RedirectStandardOutput = true })!;
    var output = git.StandardOutput.ReadToEnd().Trim();
    git.WaitForExit();
    return git.ExitCode == 0 ? output : throw new InvalidOperationException($"git {arguments} failed.");
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
