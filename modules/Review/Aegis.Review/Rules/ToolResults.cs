using System.Text.Json;
using Aegis.Contracts.Json;
using Aegis.Contracts.Models;
using Aegis.Review.Models;

namespace Aegis.Review.Rules;

// Reads the tool results of an agent run. ToolResult.Inputs is open data (object?), and after Cosmos every
// value is a JsonElement; so we always go through JSON and get the same answer for new and stored runs.
public static class ToolResults
{
    // All tool results; runs from before spec 10 have only the ones the model called.
    public static IReadOnlyList<ToolResult> All(AgentRun run) =>
        run.AllResults ?? run.ToolCalls.Select(c => c.Result).ToList();

    public static ToolResult? Find(AgentRun run, string tool) => All(run).FirstOrDefault(r => r.Tool == tool);

    // File id → codes of the risk rules that name this file. Runs from before spec 10 have no "files".
    public static ILookup<string, string> WarningsByFile(AgentRun run)
    {
        if (Find(run, "CheckRiskSignals") is not { } risks)
            return Array.Empty<string>().ToLookup(x => x);

        var inputs = ToJson(risks);
        return risks.Reasons
            .SelectMany(code => FilesOf(inputs, code).Select(file => (File: file, Code: code)))
            .ToLookup(x => x.File, x => x.Code);
    }

    // Null if there is no result, or if there was nothing to calculate (no policy, no invoice).
    public static PayoutBasis? Payout(AgentRun run)
    {
        if (Find(run, "CalculatePayout") is not { } result)
            return null;
        var inputs = ToJson(result);
        return inputs.TryGetProperty("payout", out var payout)
            ? new(inputs.GetProperty("deductible").GetDecimal(), inputs.GetProperty("sumInsured").GetDecimal(), payout.GetDecimal())
            : null;
    }

    // The file ids one risk rule names.
    public static IEnumerable<string> FilesOf(JsonElement inputs, string code) =>
        inputs.TryGetProperty(code, out var signal) && signal.TryGetProperty("files", out var files)
            ? files.EnumerateArray().Select(f => f.GetString()!)
            : [];

    public static JsonElement ToJson(ToolResult result) => JsonSerializer.SerializeToElement(result.Inputs, AegisJson.Options);
}
