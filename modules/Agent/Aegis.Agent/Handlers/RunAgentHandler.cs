using System.Text.Json;
using Aegis.Agent.Ports;
using Aegis.Agent.Rules;
using Aegis.Contracts.Json;
using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Tools.Tools;

namespace Aegis.Agent.Handlers;

// Module 5: the agent checks the claim with the tools of module 6 and writes a recommendation (5.1).
public class RunAgentHandler(
    ClaimContextLoader loader,
    IReadOnlyList<IClaimTool> tools,          // ToolCatalog.Tools()
    IReadOnlyList<IGuardrailRule> guardrail,  // Guardrail.All()
    IClaimAgent agent,                        // the model with tools in a loop
    IAgentRunStore store)                     // Cosmos "agent-runs"
{
    public const int MaxToolCalls = 8;

    public async Task HandleAsync(ClaimExtracted message)
    {
        var claimId = message.ClaimId;

        // 1. Already done? Repeated message: do nothing, and do not pay for the model again (Q.9).
        if (await store.GetStepAsync(claimId) is { Status: StepStatus.Completed })
            return;

        // 2. Load once; from here on the tools are pure functions over the context.
        var context = await loader.LoadAsync(claimId);

        // 3. Bind every tool to this claim and record each call. After MaxToolCalls the tools only
        //    answer "limit reached", so a model in a loop cannot run forever (spec 06, decision E).
        var calls = new List<ToolCall>();
        var bound = tools.Select(tool => new BoundTool(tool.Name, tool.Description, () =>
        {
            if (calls.Count >= MaxToolCalls)
                return """{"error":"ToolCallLimitReached"}""";
            var result = tool.Run(context);
            calls.Add(new ToolCall(tool.Name, result));
            return JsonSerializer.Serialize(result, AegisJson.Options);
        })).ToList();

        var prompt = PromptLibrary.Get("agent");
        var input = AgentInput.From(context.Facts);
        var outcome = await agent.RunAsync(new AgentRequest(prompt.Text, input, bound));

        // 4. Guardrail against ALL tool results, computed here in C# (5.3).
        var all = tools.ToDictionary(t => t.Name, t => t.Run(context));
        var (final, violations) = Guardrail.Apply(outcome.Result, all, guardrail);

        var now = DateTimeOffset.UtcNow;
        var result = outcome.Result;
        await store.SaveRunAsync(new AgentRun(claimId, final, result.Recommendation, result.Reasons,
            result.Summary, result.LetterDraft, calls, violations, input, prompt.Version,
            outcome.Model, outcome.InputTokens, outcome.OutputTokens, now,
            AllResults: all.Values.ToList()));   // the human sees every check, not only the ones the model asked for

        // 5. The step: Completed = a recommendation is ready for the human (module 7).
        await store.SaveStepAsync(new ClaimStep("step", claimId, message.CorrelationId, StepStatus.Completed,
            Reason: null, Attempts: 1, FinishedAt: now));
    }
}
