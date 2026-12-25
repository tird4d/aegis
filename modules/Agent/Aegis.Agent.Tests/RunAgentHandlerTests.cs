using Aegis.Agent.Handlers;
using Aegis.Agent.Rules;
using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Tools;

namespace Aegis.Agent.Tests;

public class RunAgentHandlerTests
{
    // A clean claim: invoice after the incident, policy covers water, no other claim with the same file.
    private static FakeWorld Clean() => new(invoiceDate: new DateOnly(2026, 12, 10));

    private static (RunAgentHandler, FakeStore) Handler(FakeWorld world, FakeAgent agent)
    {
        var store = new FakeStore();
        var loader = new ClaimContextLoader(world, world, world, world, world);
        return (new RunAgentHandler(loader, ToolCatalog.Tools(), Guardrail.All(), agent, store), store);
    }

    private static ClaimExtracted Message => new(FakeWorld.ClaimId, Guid.NewGuid(), 1);

    [Fact]
    public async Task Stores_the_recommendation_and_every_tool_call()
    {
        var agent = new FakeAgent(Recommendation.Approve, "CheckCoverage", "CalculatePayout");
        var (handler, store) = Handler(Clean(), agent);

        await handler.HandleAsync(Message);

        Assert.Equal(Recommendation.Approve, store.Run!.Recommendation);
        Assert.Empty(store.Run.GuardrailViolations);
        Assert.Equal(["CheckCoverage", "CalculatePayout"], store.Run.ToolCalls.Select(c => c.Tool));
        Assert.Equal(5, store.Run.AllResults!.Count);   // also the tools the model did not call (I.24)
        Assert.StartsWith("agent@", store.Run.PromptVersion);
        Assert.Equal(StepStatus.Completed, store.Step!.Status);
    }

    [Fact]
    public async Task The_model_sees_no_policy_number_and_no_file_names()
    {
        var agent = new FakeAgent(Recommendation.Approve);
        var (handler, _) = Handler(Clean(), agent);

        await handler.HandleAsync(Message);

        var input = PromptLibrary.BuildInput(agent.Request!.Input);
        Assert.DoesNotContain("POL-1001", input);
        Assert.DoesNotContain("mueller", input);
        Assert.DoesNotContain("Müller", input);
        Assert.Contains("[PERSON_1]", input);
    }

    [Fact]
    public async Task Approve_against_the_tools_becomes_refer_to_expert()
    {
        // Cologne: invoice from 2018, before the incident → risk signal. The model still says Approve.
        var world = new FakeWorld(invoiceDate: new DateOnly(2018, 2, 10));
        var (handler, store) = Handler(world, new FakeAgent(Recommendation.Approve));

        await handler.HandleAsync(Message);

        Assert.Equal(Recommendation.ReferToExpert, store.Run!.Recommendation);
        Assert.Equal(Recommendation.Approve, store.Run.ModelRecommendation);
        Assert.Equal(["ApproveDespiteRiskSignals"], store.Run.GuardrailViolations);
    }

    [Fact]
    public async Task Approve_without_a_policy_is_caught_even_if_the_model_never_checked_coverage()
    {
        var world = Clean();
        world.Policy = null;
        var (handler, store) = Handler(world, new FakeAgent(Recommendation.Approve));

        await handler.HandleAsync(Message);

        Assert.Equal(Recommendation.ReferToExpert, store.Run!.Recommendation);
        Assert.Contains("ApproveButNotCovered", store.Run.GuardrailViolations);
    }

    [Fact]
    public async Task A_more_careful_answer_than_the_tools_is_kept()
    {
        var (handler, store) = Handler(Clean(), new FakeAgent(Recommendation.ReferToExpert));

        await handler.HandleAsync(Message);

        Assert.Equal(Recommendation.ReferToExpert, store.Run!.Recommendation);
        Assert.Empty(store.Run.GuardrailViolations);
    }

    [Fact]
    public async Task Tool_calls_stop_at_the_limit()
    {
        var many = Enumerable.Repeat("GetPolicy", RunAgentHandler.MaxToolCalls + 3).ToArray();
        var (handler, store) = Handler(Clean(), new FakeAgent(Recommendation.ReferToExpert, many));

        await handler.HandleAsync(Message);

        Assert.Equal(RunAgentHandler.MaxToolCalls, store.Run!.ToolCalls.Count);
    }

    [Fact]
    public async Task Same_file_in_another_claim_reaches_the_risk_tool()
    {
        var world = Clean();
        world.SameFile = 1;
        var (handler, store) = Handler(world, new FakeAgent(Recommendation.ReferToExpert, "CheckRiskSignals"));

        await handler.HandleAsync(Message);

        Assert.Contains("SameFileInOtherClaim", store.Run!.ToolCalls.Single().Result.Reasons);
    }

    [Fact]
    public async Task A_repeated_message_does_not_call_the_model_again()
    {
        var agent = new FakeAgent(Recommendation.Approve);
        var (handler, _) = Handler(Clean(), agent);

        await handler.HandleAsync(Message);
        await handler.HandleAsync(Message);

        Assert.Equal(1, agent.Runs);
    }
}
